using System;
using RiverCheck;

public static class ClassifierTests
{
    static int checks;
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("Classifier: " + name);
        checks++;
    }
    public static void Main()
    {
        foreach (string s in new [] { "Zeno – study", "Zeno - Study", "Zeno—study", "Study | Zeno", "Zeno Solver", "zenosolver.com", "https://app.zenosolver.com/study?tree=example" })
            Check(Classifier.Tab(s).Level == Level.Close && Classifier.Tab(s).Title == "Zeno Solver", s);
        foreach (string s in new [] { "Zeno", "Zeno – philosophy", "Zeno – study - YouTube", "zenosolver.com.invalid", "notzenosolver.com", "Review | Zeno Solver" })
            Check(Classifier.Tab(s).Level == Level.Other, s);
        foreach (string s in new [] { "ChatGPT", "New chat - Claude", "Google Gemini", "Draft | chatgpt.com", "Perplexity AI", "Work — Microsoft Copilot", "https://claude.ai/new", "Qwen Chat", "DeepSeek - New Chat", "Grok", "Google AI Studio", "Open WebUI", "GigaChat", "Яндекс GPT" })
            Check(Classifier.Tab(s).Level == Level.Review, s);
        foreach (string s in new [] { "GTO Wizard", "Study | app.gtowizard.com", "DTO Poker", "Flopzilla", "PokerSnowie", "Equilab", "ICMIZER", "PLO Mastermind" })
            Check(Classifier.Tab(s).Level == Level.Close, s);
        foreach (string s in new [] { "NewPokerAnalysis", "Virtual Poker Advisor", "AI chat", "AuroraPokerSolver", "Crystal equity calculator", "Покерный тренажёр Aurora", "Расчёт эквити турнир", "NorthStarAiAssistant", "Blue LLM Chat", "Чат с нейросетью", "Быстрый ИИ помощник", "DeepPreflopTrainer" })
        {
            var r = Classifier.Tab(s);
            Check(r.Level == Level.Review && r.Why.Contains("Модель"), s);
            Check(Classifier.Unknown(new Proc { Name = s + ".exe" }) != null, s);
            Check(Classifier.Unknown(new Proc { Name = "app", Product = s }) != null, s);
        }
        foreach (string s in new [] { "", "ChatGPT - Bing", "ИИ чат — Яндекс: нашлось 20 тыс. результатов", "Weather", "poker", "AI", "AI AI AI", "poker tournament", "Calculator", "Windows Update Assistant", "Windows Terminal", "Мой чат", "Покер онлайн", "Новости покера", "Видео — YouTube", "GTO Wizard review", "Статья про ИИ помощник", "Реклама — GTO Wizard", "News | Claude", "AI chat - Google Search", "Что такое ChatGPT", "notchatgpt.com", "ChatGPT.com.fake.org", "GTO Wizard — Википедия", "ChatGPT history explained", "Windows AI camera", "Team Chat", "AI tools", "Poker client", "ads | GPT assistant", "file solver", "Office", "chatgpt.example" })
        {
            Check(Classifier.Tab(s).Level == Level.Other, s);
            Check(Classifier.Unknown(new Proc { Name = s }) == null, s);
        }
        Check(Classifier.Unknown(new Proc { Name = "app", Path = @"C:\Games\NewPokerSolver\app.exe" }) != null, "directory");
        Check(Classifier.Unknown(new Proc { Name = "app", Path = @"C:\Games\NewPokerSolver\other\app.exe" }) == null, "ancestor");
        Check(Classifier.Unknown(null) == null && Classifier.Tab(null).Level == Level.Other, "empty");
        Console.WriteLine("Classifier: " + checks + " checks passed.");
    }
}

