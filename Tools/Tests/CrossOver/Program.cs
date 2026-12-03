using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using MDPro3.BattleSpirits.Core;
using MDPro3.Duel;
using MDPro3.BattleSpirits.AI;

internal static class Program
{
    private static void Check(bool condition,string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static void Command(IDuelEngine game,int actor,string action,int index=0)
    {
        Check(game.TryExecute(actor,new BattleCommand { action=action,index=index },out var error),error);
    }
    private static void PlayMatch(CardDefinition[] cards, string[] left, string[] right, int seed)
    {
        var match = BattleMatch.Create(cards, left, right, seed);
        var bot = new BattleSpiritsBot(cards);
        for (int step = 0; step < 6000 && match.State.WinnerIndex < 0; step++)
        {
            int actor = match.DecisionPlayerIndex;
            var view = match.GetSnapshot(actor);
            Check(view.Players[1 - actor].Hand.Length == 0, "Opponent hand exposed");
            var choices = match.GetLegalCommands(actor);
            var command = bot.Choose(view, choices, BotDifficulty.Standard, seed + step);
            Check(command != null, $"No command at turn {view.TurnNumber}, phase {view.Phase}");
            bool accepted = match.TryExecute(actor, command, out string reason);
            Check(accepted, $"Seed {seed}, turn {view.TurnNumber}, {view.Phase}, {command.action}: {reason}");
            match.AssertInvariants();
        }
        Check(match.State.WinnerIndex >= 0 && match.State.Phase == MatchPhase.GameOver, $"Match did not finish for seed {seed}");
        Console.WriteLine($"Seed {seed}: player {match.State.WinnerIndex + 1} won on turn {match.State.TurnNumber}");
    }
    public static void Main(string[] args)
    {
        var root=args.Length==0 ? Directory.GetCurrentDirectory() : args[0];
        var options=new JsonSerializerOptions { IncludeFields=true,PropertyNameCaseInsensitive=true };
        options.Converters.Add(new JsonStringEnumConverter());
        var cards=JsonSerializer.Deserialize<CardsDatabase>(File.ReadAllText(Path.Combine(root,"Assets/StreamingAssets/BattleSpirits/cards.json")),options).cards;
        var decks=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Assets/StreamingAssets/BattleSpirits/starter-decks.json")))
            .RootElement.GetProperty("decks").EnumerateArray().Select(d=>d.GetProperty("cards").EnumerateArray().Select(c=>c.GetString()).ToArray()).ToArray();
        var art = new CardDefinition();
        Check(art.NeedsFrame(1024, 1024) && art.NeedsFrame(1600, 900), "Square and landscape art need a frame");
        Check(!art.NeedsFrame(720, 1000), "Printed portrait face was altered");
        art.artKind = "printed";
        Check(!art.NeedsFrame(900, 900), "Explicit printed metadata ignored");
        art.artKind = "illustration";
        Check(art.NeedsFrame(720, 1000), "Explicit illustration metadata ignored");

        var game=new BattleSpiritsEngine(BattleMatch.Create(cards,decks[0],decks[1]));
        Command(game,0,"opening");Command(game,1,"opening");
        var phases=new[]{ MatchPhase.Start,MatchPhase.Core,MatchPhase.Draw,MatchPhase.Refresh,MatchPhase.Main,MatchPhase.Attack,MatchPhase.End };
        foreach(var phase in phases)
        {
            Check(game.State.Phase==phase,"Unexpected turn phase: "+game.State.Phase);
            if(phase==MatchPhase.Core)Check(game.State.Players[0].Reserve.Total==5,"First Core Step failed");
            Command(game,game.DecisionPlayerIndex,"advance");
        }
        Check(game.State.TurnNumber==2 && game.State.ActivePlayerIndex==1,"Turn handoff failed");
        Check(game.GetSnapshot(0).Players[1].Hand.Length==0,"Opponent hand was disclosed");
        for (int i = 0; i < decks.Length; i++)
            PlayMatch(cards, decks[i], decks[(i + 1) % decks.Length], 2026 + i);
        Console.WriteLine("CrossOver: seven phases, first core, turn handoff, hidden hand passed.");
    }
}
