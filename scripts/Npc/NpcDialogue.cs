using System;
using System.Collections.Generic;
using System.Linq;

namespace MedievalLife;

/// <summary>Builds the conversation menus for villagers. All NPC interaction flows through here.</summary>
public static class NpcDialogue
{
    private record struct Opt(string Label, Action Action);

    public static void Open(Npc npc, string text = null)
    {
        var g = Game.I;
        var def = npc.Def;
        g.Quests.OnTalkedTo(def.Id);

        string stage = g.Relationships.Stage(def.Id);
        string greeting = text ?? (g.Relationships.SpouseId == def.Id ? "Welcome back, love. How was your day?" : def.Greeting);
        string header = $"{greeting}\n\n[{stage} · {npc.Mood} · {npc.Activity}]";

        var opts = new List<Opt>();

        // Quests ready to hand in.
        foreach (var q in g.Quests.Active.Where(q => q.TurnInNpc == def.Id && g.Quests.IsReady(q)).ToList())
            opts.Add(new($"★ Complete: {q.Title}", () => TurnIn(npc, q)));

        // Quests on offer.
        foreach (var q in QuestDatabase.GivenBy(def.Id).Where(g.Quests.CanAccept).ToList())
            opts.Add(new($"! Quest: {q.Title}", () => OfferQuest(npc, q)));

        opts.Add(new("Chat", () => Open(npc, g.Relationships.Chat(def))));
        if (def.Shop != null) opts.Add(new("Trade", () => Shop(npc)));
        opts.Add(new("Sell goods", () => Sell(npc)));
        opts.Add(new("Give a gift", () => GiftMenu(npc)));
        if (g.Relationships.CanPropose(def))
            opts.Add(new("♥ Propose marriage", () => Open(npc, g.Relationships.Propose(def))));

        AddRoleOptions(npc, opts);

        if (def.Role != NpcRole.Guard && g.Relationships.SpouseId != def.Id)
            opts.Add(new("Threaten (evil)", () => Open(npc, g.Relationships.Threaten(def))));

        opts.Add(new("Goodbye", null));
        Show(npc, header, opts);
    }

    private static void AddRoleOptions(Npc npc, List<Opt> opts)
    {
        var g = Game.I;
        var rel = g.Relationships.Get(npc.Def.Id);
        switch (npc.Def.Role)
        {
            case NpcRole.Innkeeper:
                opts.Add(new("Rent a room and sleep (5 gold)", () =>
                {
                    if (!g.Inventory.SpendGold(5)) { Open(npc, "\"No coin, no bed.\""); return; }
                    Hud.I.CloseDialogue();
                    LifeActions.Sleep();
                }));
                break;

            case NpcRole.Farmer:
                opts.Add(new("Work the fields (2 hours)", () =>
                {
                    if (!g.Stats.TrySpendStamina(30)) { Open(npc, "You're too tired to work right now."); return; }
                    int pay = 8 + g.Stats.SkillLevel(Skill.Labor) * 2;
                    g.Clock.AddMinutes(120);
                    g.Inventory.AddGold(pay);
                    g.Stats.AddSkillXp(Skill.Labor, 20);
                    g.Relationships.ChangeAffection(npc.Def.Id, 2);
                    Open(npc, $"You toil in the fields for two hours and earn {pay} gold.");
                }));
                break;

            case NpcRole.Beggar:
                if (rel.LastGiftDay != g.Clock.Day)
                {
                    opts.Add(new("Give him 5 gold (good)", () =>
                    {
                        if (!g.Inventory.SpendGold(5)) { Open(npc, "You don't have 5 gold."); return; }
                        rel.LastGiftDay = g.Clock.Day;
                        g.Relationships.ChangeAffection(npc.Def.Id, 8);
                        g.Morality.Act(4, 1, "You give alms to Old Wil.");
                        Open(npc, "\"Bless you. There's still kindness in this world.\"");
                    }));
                }
                opts.Add(new("Kick him (evil)", () =>
                {
                    g.Relationships.ChangeAffection(npc.Def.Id, -15);
                    g.Morality.Act(-6, 1, "You kick Old Wil into the dirt.");
                    Open(npc, "\"Oof! ...Cruel. Cruel.\"");
                }));
                break;
        }
    }

    private static void OfferQuest(Npc npc, QuestDef q)
    {
        Show(npc, $"{q.Title}\n\n{q.Description}\n\nReward: {RewardText(q)}", new List<Opt>
        {
            new("Accept", () => { Game.I.Quests.Accept(q); Open(npc, "\"Thank you. Good luck.\""); }),
            new("Not now", () => Open(npc)),
        });
    }

    private static string RewardText(QuestDef q)
    {
        if (q.Good != null) return "Depends on your choice...";
        var parts = new List<string>();
        if (q.RewardGold > 0) parts.Add($"{q.RewardGold} gold");
        if (q.RewardXp > 0) parts.Add($"{q.RewardXp} XP");
        if (q.RewardItem != null) parts.Add(ItemDatabase.NameOf(q.RewardItem));
        return string.Join(", ", parts);
    }

    private static void TurnIn(Npc npc, QuestDef q)
    {
        if (q.Good == null)
        {
            Game.I.Quests.TurnIn(q);
            Open(npc, "\"You've done well. Here's your reward.\"");
            return;
        }
        Show(npc, $"{q.Title}\n\nWhat do you do?", new List<Opt>
        {
            new($"{q.Good.Label} (good)", () => { Game.I.Quests.TurnIn(q, q.Good); Open(npc, q.Good.Outcome); }),
            new($"{q.Evil.Label} (evil)", () =>
            {
                Game.I.Quests.TurnIn(q, q.Evil);
                Game.I.Relationships.ChangeAffection(npc.Def.Id, -10);
                Open(npc, q.Evil.Outcome);
            }),
            new("Back", () => Open(npc)),
        });
    }

    // ---- Trading ----

    public static int BuyPrice(ItemDef item, string npcId)
    {
        var g = Game.I;
        float discount = 0.04f * (g.Stats.SkillLevel(Skill.Trade) - 1) + Math.Max(0, g.Relationships.Get(npcId).Affection) / 500f;
        return Math.Max(1, (int)MathF.Round(item.Value * Math.Max(0.6f, 1f - discount)));
    }

    public static int SellPrice(ItemDef item) =>
        Math.Max(1, (int)(item.Value * 0.5f * (1f + 0.05f * (Game.I.Stats.SkillLevel(Skill.Trade) - 1))));

    private static void Shop(Npc npc, string text = null)
    {
        var g = Game.I;
        var opts = npc.Def.Shop
            .Select(ItemDatabase.Get)
            .Select(item => new Opt($"Buy {item.Name} — {BuyPrice(item, npc.Def.Id)}g", () =>
            {
                int price = BuyPrice(item, npc.Def.Id);
                if (!g.Inventory.SpendGold(price)) { Shop(npc, "You can't afford that."); return; }
                g.Inventory.Add(item.Id);
                g.Stats.AddSkillXp(Skill.Trade, Math.Max(2, price / 5));
                Shop(npc, $"Bought {item.Name}.");
            }))
            .ToList();
        opts.Add(new("Back", () => Open(npc)));
        Show(npc, $"{text ?? "Take a look."}\n\nYour gold: {g.Inventory.Gold}", opts);
    }

    private static void Sell(Npc npc, string text = null)
    {
        var g = Game.I;
        var opts = g.Inventory.Items.Keys
            .Select(ItemDatabase.Get)
            .Where(i => i != null && i.Kind != ItemKind.Quest && i.Id != g.Inventory.EquippedWeapon)
            .Select(item => new Opt($"Sell {item.Name} (x{g.Inventory.Count(item.Id)}) — {SellPrice(item)}g", () =>
            {
                int price = SellPrice(item);
                g.Inventory.Remove(item.Id);
                g.Inventory.AddGold(price);
                g.Stats.AddSkillXp(Skill.Trade, Math.Max(1, price / 4));
                Sell(npc, $"Sold {item.Name} for {price} gold.");
            }))
            .ToList();
        opts.Add(new("Back", () => Open(npc)));
        Show(npc, $"{text ?? (opts.Count == 1 ? "You have nothing to sell." : "What are you selling?")}\n\nYour gold: {g.Inventory.Gold}", opts);
    }

    private static void GiftMenu(Npc npc)
    {
        var g = Game.I;
        var opts = g.Inventory.Items.Keys
            .Select(ItemDatabase.Get)
            .Where(i => i != null && i.Kind is ItemKind.Gift or ItemKind.Food)
            .Select(item => new Opt($"Give {item.Name}", () => Open(npc, g.Relationships.Gift(npc.Def, item.Id))))
            .ToList();
        opts.Add(new("Back", () => Open(npc)));
        Show(npc, opts.Count == 1 ? "You have nothing suitable to give." : "What will you give?", opts);
    }

    private static void Show(Npc npc, string text, List<Opt> opts) =>
        Hud.I.ShowDialogue(npc.Def.Name, text, opts.Select(o => (o.Label, o.Action)).ToList(), npc);
}
