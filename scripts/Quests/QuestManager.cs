using System;
using System.Collections.Generic;
using System.Linq;

namespace MedievalLife;

public class QuestProgress
{
    public int Count { get; set; }
    public bool Talked { get; set; }
}

public class QuestManager
{
    private readonly Dictionary<string, QuestProgress> _active = new();
    private readonly HashSet<string> _completed = new();

    public event Action Changed;

    public IEnumerable<QuestDef> Active => _active.Keys.Select(QuestDatabase.Get).Where(q => q != null);
    public IEnumerable<string> Completed => _completed;
    public bool IsActive(string id) => _active.ContainsKey(id);
    public bool IsCompleted(string id) => _completed.Contains(id);

    public bool CanAccept(QuestDef q) =>
        !IsActive(q.Id)
        && !IsCompleted(q.Id)
        && Game.I.Stats.Level >= q.MinLevel
        && (q.RequiresQuest == null || IsCompleted(q.RequiresQuest));

    public void Accept(QuestDef q)
    {
        if (!CanAccept(q)) return;
        _active[q.Id] = new QuestProgress();
        Game.I.Notify($"Quest accepted: {q.Title}");
        Changed?.Invoke();
    }

    public int Progress(QuestDef q)
    {
        if (!_active.TryGetValue(q.Id, out var p)) return 0;
        return q.Type switch
        {
            ObjectiveType.Collect => Math.Min(Game.I.Inventory.Count(q.Target), q.Required),
            ObjectiveType.Talk => p.Talked ? 1 : 0,
            _ => Math.Min(p.Count, q.Required),
        };
    }

    public bool IsReady(QuestDef q) => IsActive(q.Id) && Progress(q) >= q.Required;

    public string ProgressText(QuestDef q) =>
        IsReady(q) ? $"Return to {NpcRegistry.NameOf(q.TurnInNpc)}"
        : q.Type switch
        {
            ObjectiveType.Kill => $"Slay {q.Target}s: {Progress(q)}/{q.Required}",
            ObjectiveType.Collect => $"{ItemDatabase.NameOf(q.Target)}: {Progress(q)}/{q.Required}",
            _ => $"Speak with {NpcRegistry.NameOf(q.Target)}",
        };

    // ---- Event hooks called by gameplay code ----

    public void OnEnemyKilled(string enemyType)
    {
        foreach (var q in Active.Where(q => q.Type == ObjectiveType.Kill && q.Target == enemyType))
        {
            _active[q.Id].Count++;
            if (IsReady(q)) Game.I.Notify($"{q.Title}: objective complete!");
        }
        Changed?.Invoke();
    }

    /// <summary>Called whenever the player talks to an NPC. Completes "talk to" objectives.</summary>
    public void OnTalkedTo(string npcId)
    {
        foreach (var q in Active.Where(q => q.Type == ObjectiveType.Talk && q.Target == npcId))
            _active[q.Id].Talked = true;
        Changed?.Invoke();
    }

    public void NotifyInventoryChanged() => Changed?.Invoke();

    /// <summary>Hand in a finished quest. choice is null for quests without a moral choice.</summary>
    public void TurnIn(QuestDef q, QuestChoice choice = null)
    {
        if (!IsReady(q)) return;
        var g = Game.I;
        if (q.Type == ObjectiveType.Collect && q.ConsumeItems) g.Inventory.Remove(q.Target, q.Required);

        int gold = choice?.Gold ?? q.RewardGold;
        int xp = choice?.Xp ?? q.RewardXp;
        string item = choice != null ? choice.RewardItem : q.RewardItem;

        _active.Remove(q.Id);
        _completed.Add(q.Id);

        g.Notify($"Quest complete: {q.Title}");
        if (!string.IsNullOrEmpty(choice?.Outcome)) g.Notify(choice.Outcome);
        if (gold > 0) { g.Inventory.AddGold(gold); g.Notify($"+{gold} gold"); }
        if (item != null) g.Inventory.Add(item);
        g.Stats.AddXp(xp);
        g.Notify($"+{xp} XP");
        g.Morality.Act(choice?.Alignment ?? q.Alignment, choice?.Renown ?? q.Renown);
        Changed?.Invoke();
    }

    /// <summary>Daily bounties become available again each dawn.</summary>
    public void ResetDailyQuests()
    {
        foreach (var q in QuestDatabase.All.Where(q => q.Daily)) _completed.Remove(q.Id);
        Changed?.Invoke();
    }

    public void WriteTo(SaveData d)
    {
        d.ActiveQuests = new Dictionary<string, QuestProgress>(_active);
        d.CompletedQuests = _completed.ToList();
    }

    public void ReadFrom(SaveData d)
    {
        _active.Clear();
        _completed.Clear();
        foreach (var kv in d.ActiveQuests) _active[kv.Key] = kv.Value;
        foreach (var id in d.CompletedQuests) _completed.Add(id);
        Changed?.Invoke();
    }
}
