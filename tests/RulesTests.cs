using System;
using RiverCheck;

// Проверяем синтетические описания. Тесты не обращаются к процессам Windows.
public static class RulesTests
{
    static int total;
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
        total++;
    }
    static void Expect(Proc app, Level expected, string category = "")
    {
        var r = Rules.Match(app);
        Check(r.Level == expected && !String.IsNullOrWhiteSpace(r.Why) && !String.IsNullOrWhiteSpace(r.Title)
            && (category.Length == 0 || category == r.Title),
            app.Name + " / " + app.Product + " -> " + r.Level + " / " + r.Title);
    }
    static void CheckNames(Level level, string names, string category = "")
    {
        foreach (string name in names.Split('|'))
        {
            Expect(new Proc { Name = name }, level, category);
            Expect(new Proc { Name = name.ToUpperInvariant() + ".EXE", HasWindow = true }, level, category);
            Expect(new Proc { Name = "app", Product = " " + name + " " }, level, category);
        }
    }
    public static void Main()
    {
        CheckNames(Level.Close, "HRC|Equilab|GTO+|PioSolver2|MonkerSolver|GTO Wizard|ICMIZER 3|PokerSnowie|FlopzillaPro|HoldemResources Calculator|PokerTracker4HUD|Hand2Note|DriveHUD 2|H2NCoinPokerDesktop|OpenHoldem|Poker Bot|PokerStove|DTO Poker|Simple Postflop|SharkScope Desktop|PokerRanger");
        CheckNames(Level.Close, "PioViewer|PioSOLVER3-edge", "Солвер и расчёты");
        CheckNames(Level.Other, "PioViewerNotes|PioViewerUpdate|MyPioViewer");
        Expect(new Proc { Name = "PioViewer.exe", Product = null, HasWindow = true }, Level.Close, "Солвер и расчёты");
        CheckNames(Level.Review, "ChatGPT|OpenAI.ChatGPT|Codex|codex-code-mode-host|codex-computer-use-swift|Claude|Claude Code|claude-code|Gemini|Copilot|Microsoft.Copilot|Microsoft 365 Copilot|GitHub Copilot|Cursor|Ollama|Ollama app|LM Studio|Perplexity|DeepSeek|Grok|Jan|GPT4All|Windsurf|Open WebUI|DeepChat|Msty|AnythingLLM|Qwen|Poe|OpenCode|llama-server|OpenCode Desktop|Cherry Studio|OpenClaw|koboldcpp|Aider|Antigravity", "ИИ-помощник");
        CheckNames(Level.Review, "python|pythonw|python3.14|python314|pypy3|jupyter-lab|py|pythonservice", "Python");
        CheckNames(Level.Review, "RustDesk|AnyDesk|TeamViewer|mstsc|QuickAssist|Chrome Remote Desktop|AutoHotkeyU64|AutoIt3|hvk|OBS64|bdcam|Overwolf|NVIDIA Overlay|VirtualBoxVM|Jurojin|YASB|macrorecorder|node|pwsh|javaw|node_repl");
        CheckNames(Level.Info, "chrome|Brave|msedge|browser|Firefox|Telegram|DiscordCanary|SotaVPN|kittend|mullvad-daemon|lghub_agent|lghub_updater|logi_lamparray_service.AMD64|ms-teams|Tor|OpenVPN|Viber|Signal|Slack|WhatsApp|codex-windows-sandbox-service");
        CheckNames(Level.Other, "explorer|conhost|SYSTEM|nvcontainer|notpython|pythonLibrary|Launcher|hrc-helper|codexCopy|Janitor|cursor-manager|microsoft-copilot-notes|grokking|poetry|POEditor|calculator|chat|random-poker|assistant|GeminiBackup|ai|powershell-tools");
        Expect(new Proc { Name = "node", Path = @"C:\Apps\.codex\bin\node.exe" }, Level.Review, "ИИ-помощник");
        Expect(new Proc { Name = "node", Path = @"C:\Apps\.codex-copy\bin\node.exe" }, Level.Review, "Скрипты и команды");
        Expect(new Proc { Name = "Launcher", Path = @"D:\Jurojin\Launcher\Launcher.exe" }, Level.Review);
        Expect(new Proc { Name = "javaw", Path = @"D:\HoldemResources\HRC\javaw.exe" }, Level.Close);
        Expect(new Proc { Name = "javaw", Path = @"D:\Other\javaw.exe" }, Level.Review);
        Expect(new Proc { Name = "MyApp", Python = true }, Level.Review, "Встроенный Python");
        Expect(new Proc { Name = "MyApp", HasWindow = true }, Level.Other, "Окно приложения");
        Expect(new Proc { Name = null, Path = null, Product = null }, Level.Other);
        foreach (string name in new [] { "PokerStars", "GGNet", "PokerOK", "GGPoker", "Poker", "888Poker", "PacificPoker", "CoinPoker", "Winamax", "PartyPoker" })
            Check(Rules.IsRoom(new Proc { Name = name }), name);
        Check(Rules.IsRoom(new Proc { Name = "launcher", Path = @"D:\PokerStars\bin\launcher.exe" }), "client path");
        Check(!Rules.IsRoom(new Proc { Name = "launcher", Path = @"D:\PokerStarsTools\launcher.exe" }), "path boundary");
        Check(!Rules.IsRoom(new Proc { Name = "PokerTracker4" }), "tracker");
        Console.WriteLine("Rules: " + total + " checks passed.");
    }
}

