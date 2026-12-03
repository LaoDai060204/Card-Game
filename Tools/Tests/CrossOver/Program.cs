using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using MDPro3.BattleSpirits.Core;
using MDPro3.Duel;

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
    public static void Main(string[] args)
    {
        var root=args.Length==0 ? Directory.GetCurrentDirectory() : args[0];
        var options=new JsonSerializerOptions { IncludeFields=true,PropertyNameCaseInsensitive=true };
        options.Converters.Add(new JsonStringEnumConverter());
        var cards=JsonSerializer.Deserialize<CardsDatabase>(File.ReadAllText(Path.Combine(root,"Assets/StreamingAssets/BattleSpirits/cards.json")),options).cards;
        var decks=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Assets/StreamingAssets/BattleSpirits/starter-decks.json")))
            .RootElement.GetProperty("decks").EnumerateArray().Select(d=>d.GetProperty("cards").EnumerateArray().Select(c=>c.GetString()).ToArray()).ToArray();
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
        Console.WriteLine("CrossOver: seven phases, first core, turn handoff, hidden hand passed.");
    }
}
