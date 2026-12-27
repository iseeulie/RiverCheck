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
        foreach (string s in new [] {
            "Pokerrechner", "Handanalyse beim Poker", "Pokeranalyse", "KI-Assistent",
            "Pokerassistent", "Asistente de póquer", "Assistente de poker", "Estatísticas de pôquer",
            "OrionKiChat", "Chat mit künstlicher Intelligenz", "AsistenteIA", "Chat con inteligencia artificial",
            "Calculadora de póker", "Análisis de manos de póquer", "Entrenador de poker",
            "Assistente de IA", "Chat com inteligência artificial", "Treinador de pôquer",
            "Calculadora de poker", "Análise de mãos de pôquer", "Agente de IA"
        })
        {
            Check(Classifier.Tab(s).Level == Level.Review, "localized title: " + s);
            var proc = Classifier.Unknown(new Proc { Name = "Other", Description = s });
            Check(proc != null && proc.Level == Level.Review, "localized description: " + s);
            var exe = Classifier.Unknown(new Proc { Name = s + ".exe" });
            Check(exe != null && exe.Level == Level.Review, "localized executable: " + s);
        }
        Check(Classifier.Tab("Análise de pôquer").Why.Contains("análise"), "original wording");
        Check(Classifier.Tab("GitHub Copilot").Level == Level.Review, "Copilot service");
        Check(Classifier.Tab("Hand Review – GTO Wizard").Level == Level.Review, "ambiguous study workspace");
        foreach (string s in new [] {
            "Anleitung | GTO Wizard", "KI-Assistent – Google-Suche", "Nachrichten | ChatGPT",
            "Noticias de hoy | GTO Wizard", "Guía de análisis de póker", "Asistente de IA – Buscar con Google",
            "Notícias | GTO Wizard", "Assistente de IA - Pesquisa Google", "Como usar a calculadora de pôquer",
            "Hand Review – GTO Wizard - YouTube", "Copilot - GitHub", "GitHub Copilot | Documentation"
        })
        {
            Check(Classifier.IsArticle(s), "reference filter: " + s);
            Check(Classifier.Tab(s).Level == Level.Other, "unflagged reference: " + s);
        }
        foreach (string s in new [] {
            "KI", "IA", "KI Kamera", "Pokerturnier", "Rechner", "Torneo de póker",
            "Poker Turnier-Assistent", "Asistente de reglas de póker", "Assistente de torneio de poker",
            "Asistente de actualización", "Cámara IA", "Calculadora", "Editor de fotos com IA",
            "Torneio de pôquer", "Assistente de instalação", "PioViewerNotes"
        })
        {
            Check(Classifier.Tab(s).Level == Level.Other, "neutral title: " + s);
            Check(Classifier.Unknown(new Proc { Name = s }) == null, "neutral app: " + s);
        }
        Check(Classifier.Unknown(new Proc { Name = "app", Path = @"C:\Games\NewPokerSolver\app.exe" }) != null, "directory");
        Check(Classifier.Unknown(new Proc { Name = "app", Path = @"C:\Games\NewPokerSolver\other\app.exe" }) == null, "ancestor");
        Check(Classifier.Unknown(null) == null && Classifier.Tab(null).Level == Level.Other, "empty");
        Console.WriteLine("Classifier: " + checks + " checks passed.");
    }
}

