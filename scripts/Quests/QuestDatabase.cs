using System.Collections.Generic;
using System.Linq;

namespace MedievalLife;

public enum ObjectiveType { Kill, Collect, Talk }

/// <summary>An optional moral choice offered when the quest is handed in.</summary>
public record QuestChoice(string Label, int Gold, int Xp, int Alignment, int Renown, string RewardItem = null, string Outcome = "");

public class QuestDef
{
    public string Id;
    public string Title;
    public string Description;
    public string GiverId;            // NPC who offers the quest
    public string TurnInId;           // NPC who receives it (defaults to giver)
    public int MinLevel = 1;
    public string RequiresQuest;      // must have completed this first
    public bool Daily;                // repeatable bounty, resets each dawn
    public ObjectiveType Type;
    public string Target;             // enemy type, item id, or NPC id
    public int Required = 1;
    public bool ConsumeItems = true;  // collect quests take the items on turn-in

    public int RewardGold;
    public int RewardXp;
    public string RewardItem;
    public int Alignment;
    public int Renown = 5;

    public QuestChoice Good;          // if set, turn-in asks the player to choose
    public QuestChoice Evil;

    public string TurnInNpc => TurnInId ?? GiverId;
}

/// <summary>Quest content. Add new quests here; NPCs automatically offer the ones they give.</summary>
public static class QuestDatabase
{
    private static readonly Dictionary<string, QuestDef> Quests = new();

    static QuestDatabase()
    {
        Add(new QuestDef
        {
            Id = "wolf_bounty", Title = "Bounty: Wolves", GiverId = "gareth", Daily = true,
            Description = "Wolves have been taking sheep. Slay 4 in the eastern woods.",
            Type = ObjectiveType.Kill, Target = "wolf", Required = 4,
            RewardGold = 30, RewardXp = 60, Alignment = 1, Renown = 4,
        });
        Add(new QuestDef
        {
            Id = "bandit_bounty", Title = "Bounty: Bandits", GiverId = "gareth", Daily = true, MinLevel = 3,
            Description = "Bring Captain Gareth 3 bandit tokens from the camp to the north-west.",
            Type = ObjectiveType.Collect, Target = "bandit_token", Required = 3,
            RewardGold = 60, RewardXp = 120, Alignment = 2, Renown = 8,
        });
        Add(new QuestDef
        {
            Id = "stolen_harvest", Title = "The Stolen Harvest", GiverId = "tomas",
            Description = "Bandits stole Tomas's harvest money. Recover the sack of stolen goods from their camp.",
            Type = ObjectiveType.Collect, Target = "stolen_goods", Required = 1, MinLevel = 2,
            RewardXp = 150, Renown = 15,
            Good = new QuestChoice("Return every coin to Tomas", 15, 150, 15, 15, "honey_cake",
                "Tomas weeps with gratitude. The whole village hears of your honesty."),
            Evil = new QuestChoice("Claim the bandits took it all (keep the gold)", 120, 150, -20, 10, null,
                "Tomas's shoulders sag. You walk away with a heavy purse."),
        });
        Add(new QuestDef
        {
            Id = "herbs_for_elowen", Title = "Herbs for the Sick", GiverId = "elowen",
            Description = "Elowen needs 5 healing herbs from around the village to treat a fever.",
            Type = ObjectiveType.Collect, Target = "herb", Required = 5,
            RewardGold = 25, RewardXp = 80, Alignment = 5, Renown = 5, RewardItem = "meat_pie",
        });
        Add(new QuestDef
        {
            Id = "smith_delivery", Title = "A Blade for the Captain", GiverId = "aldric", TurnInId = "gareth",
            Description = "Deliver word to Captain Gareth that his new sword is ready.",
            Type = ObjectiveType.Talk, Target = "gareth",
            RewardGold = 15, RewardXp = 40, Renown = 3,
        });
        Add(new QuestDef
        {
            Id = "village_champion", Title = "Champion of Ashford", GiverId = "gareth",
            RequiresQuest = "stolen_harvest", MinLevel = 5,
            Description = "Prove yourself: defeat 10 bandits to earn the village's highest honour.",
            Type = ObjectiveType.Kill, Target = "bandit", Required = 10,
            RewardGold = 100, RewardXp = 400, Renown = 60, Alignment = 5, RewardItem = "oathkeeper",
        });
    }

    private static void Add(QuestDef q) => Quests[q.Id] = q;

    public static QuestDef Get(string id) => Quests.TryGetValue(id, out var q) ? q : null;
    public static IEnumerable<QuestDef> GivenBy(string npcId) => Quests.Values.Where(q => q.GiverId == npcId);
    public static IEnumerable<QuestDef> All => Quests.Values;
}
