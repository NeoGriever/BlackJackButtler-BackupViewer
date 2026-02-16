using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BlackJackButtler.BackupViewer.Services;

public class DataLoader
{
    public DataLoader(string configFilePath, string dataDirPath)
    {
        ConfigPath = configFilePath;
        SessionPath = Path.Combine(dataDirPath, "active_session.json");
        LogsDir = Path.Combine(dataDirPath, "logs");
        DefaultsPath = Path.Combine(dataDirPath, "defaults.json");
    }

    public string ConfigPath { get; }
    public string SessionPath { get; }
    public string LogsDir { get; }
    public string DefaultsPath { get; }

    // --- Configuration ---

    public string? LoadConfigRaw()
    {
        if (!File.Exists(ConfigPath))
            return null;

        var raw = File.ReadAllText(ConfigPath);
        return FormatJson(raw);
    }

    public JObject? LoadConfigParsed()
    {
        if (!File.Exists(ConfigPath))
            return null;

        try
        {
            var raw = File.ReadAllText(ConfigPath);
            return JObject.Parse(raw);
        }
        catch
        {
            return null;
        }
    }

    // --- Session ---

    public bool SessionExists => File.Exists(SessionPath);

    public string? LoadSessionRaw()
    {
        if (!File.Exists(SessionPath))
            return null;

        var raw = File.ReadAllText(SessionPath);
        return FormatJson(raw);
    }

    public JObject? LoadSessionParsed()
    {
        if (!File.Exists(SessionPath))
            return null;

        try
        {
            var raw = File.ReadAllText(SessionPath);
            return JObject.Parse(raw);
        }
        catch
        {
            return null;
        }
    }

    // --- Logs ---

    public List<string> GetLogFiles()
    {
        if (!Directory.Exists(LogsDir))
            return new List<string>();

        return Directory.GetFiles(LogsDir, "bjb_log_*.txt")
            .OrderByDescending(f => f)
            .ToList();
    }

    public string? LoadLogFile(string path)
    {
        if (!File.Exists(path))
            return null;

        return File.ReadAllText(path);
    }

    // --- Write ---

    public void SaveToFile(string path, string content)
    {
        var dir = Path.GetDirectoryName(path);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(path, content);
    }

    public void SaveConfigBack(string content)
    {
        SaveToFile(ConfigPath, content);
    }

    public void SaveSessionBack(string content)
    {
        SaveToFile(SessionPath, content);
    }

    // --- Helpers ---

    public static string FormatJson(string raw)
    {
        try
        {
            var token = JToken.Parse(raw);
            return token.ToString(Formatting.Indented);
        }
        catch
        {
            return raw;
        }
    }

    public static bool IsValidJson(string text)
    {
        try
        {
            JToken.Parse(text);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // --- Summary extraction helpers ---

    public static string ExtractConfigSummary(JObject config)
    {
        var lines = new List<string>();

        lines.Add($"Version: {config.Value<int>("Version")}");
        lines.Add($"User Level: {config.Value<string>("CurrentLevel") ?? "Unknown"}");
        lines.Add($"Min Bet: {config.Value<long>("MinBet"):N0}");
        lines.Add($"Max Bet: {config.Value<long>("MaxBet"):N0}");

        var batches = config["MessageBatches"] as JArray;
        lines.Add($"Message Batches: {batches?.Count ?? 0}");

        var regexes = config["UserRegexes"] as JArray;
        lines.Add($"User Regexes: {regexes?.Count ?? 0}");

        var cmdGroups = config["CommandGroups"] as JArray;
        var customCmdGroups = config["CustomCommandGroups"] as JArray;
        lines.Add($"Command Groups: {(cmdGroups?.Count ?? 0) + (customCmdGroups?.Count ?? 0)}");

        lines.Add($"Overall Income: {config.Value<long>("OverallIncome"):N0}");
        lines.Add($"Overall Expense: {config.Value<long>("OverallExpense"):N0}");
        var income = config.Value<long>("OverallIncome");
        var expense = config.Value<long>("OverallExpense");
        lines.Add($"Profit: {income - expense:N0}");
        lines.Add($"Overall Rounds: {config.Value<int>("OverallRounds"):N0}");

        return string.Join("\n", lines);
    }

    public static string ExtractSessionSummary(JObject session)
    {
        var lines = new List<string>();

        var timestamp = session.Value<string>("TimestampUtc") ?? session.Value<string>("Timestamp");
        if (timestamp != null)
            lines.Add($"Timestamp: {timestamp}");

        var phase = session.Value<string>("Phase") ?? session.Value<string>("CurrentPhase");
        if (phase != null)
            lines.Add($"Phase: {phase}");

        var reason = session.Value<string>("Reason");
        if (!string.IsNullOrEmpty(reason))
            lines.Add($"Reason: {reason}");

        // Dealer
        var dealer = session["Dealer"] as JObject;
        if (dealer != null)
        {
            lines.Add("");
            lines.Add("--- Dealer ---");
            AppendPlayerSummary(lines, dealer);
        }

        // Players
        var players = session["Players"] as JArray;
        if (players != null)
        {
            lines.Add("");
            lines.Add($"--- Players ({players.Count}) ---");
            foreach (var p in players)
            {
                if (p is JObject player)
                {
                    lines.Add("");
                    AppendPlayerSummary(lines, player);
                }
            }
        }

        return string.Join("\n", lines);
    }

    private static void AppendPlayerSummary(List<string> lines, JObject player)
    {
        var name = player.Value<string>("Alias");
        if (string.IsNullOrWhiteSpace(name))
            name = player.Value<string>("Name");

        lines.Add($"  Name: {name ?? "Unknown"}");
        lines.Add($"  Bank: {player.Value<long>("Bank"):N0}");
        lines.Add($"  Current Bet: {player.Value<long>("CurrentBet"):N0}");

        var hands = player["Hands"] as JArray;
        if (hands != null)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                if (hands[i] is JObject hand)
                {
                    var cards = hand["Cards"] as JArray;
                    var cardStr = "none";
                    if (cards != null && cards.Count > 0)
                    {
                        var cardLabels = cards.Select(c =>
                        {
                            var symbol = c.Value<string>("Symbol") ?? "?";
                            var label = c.Value<string>("ValueLabel") ?? c.Value<int>("Value").ToString();
                            return $"{symbol}{label}";
                        });
                        cardStr = string.Join(" ", cardLabels);
                    }

                    var score = CalculateHandScore(cards);
                    var bust = hand.Value<bool>("IsBust") ? " BUST" : "";
                    var bj = hand.Value<bool>("IsNaturalBlackJack") ? " BJ" : "";
                    var stand = hand.Value<bool>("IsStand") ? " STAND" : "";
                    var dd = hand.Value<bool>("IsDoubleDown") ? " DD" : "";
                    var bet = hand.Value<long>("Bet");

                    lines.Add($"  Hand #{i + 1}: {cardStr} ({score}{bj}{bust}{stand}{dd}) Bet: {bet:N0}");
                }
            }
        }
    }

    private static int CalculateHandScore(JArray? cards)
    {
        if (cards == null || cards.Count == 0) return 0;

        int total = 0;
        int aces = 0;
        foreach (var c in cards)
        {
            int val = c.Value<int>("Value");
            if (val == 1) { aces++; total += 11; }
            else if (val >= 10) total += 10;
            else total += val;
        }

        while (total > 21 && aces > 0) { total -= 10; aces--; }

        return total;
    }

    public static string ExtractStatsSummary(JObject config)
    {
        var lines = new List<string>();

        var income = config.Value<long>("OverallIncome");
        var expense = config.Value<long>("OverallExpense");
        var rounds = config.Value<int>("OverallRounds");

        lines.Add($"Overall Income:   {income:N0} Gil");
        lines.Add($"Overall Expense:  {expense:N0} Gil");
        lines.Add($"Profit:           {income - expense:N0} Gil");
        lines.Add($"Total Rounds:     {rounds:N0}");

        if (rounds > 0)
        {
            lines.Add($"Avg Income/Round: {income / rounds:N0} Gil");
            lines.Add($"Avg Expense/Round:{expense / rounds:N0} Gil");
        }

        return string.Join("\n", lines);
    }
}
