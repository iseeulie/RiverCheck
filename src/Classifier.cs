using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RiverCheck
{
    public static class Classifier
    {
        const RegexOptions Flags = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        // Ищем отдельную подпись сервиса, а не упоминание в предложении.
        static readonly Regex Sections = new Regex(@"\s+[–—\-:]\s+|[|·•»›]", Flags);
        static readonly Regex Ai = Label(@"chat ?gpt|openai (playground|chat)|chat\.openai\.com|chatgpt\.com|claude( ai| code)?|claude\.ai|(google )?gemini|gemini\.google\.com|google ai studio|aistudio\.google\.com|notebooklm(\.google\.com)?|(microsoft (365 )?|github )?copilot|copilot\.microsoft\.com|perplexity( ai|\.ai)?|deepseek( chat)?|chat\.deepseek\.com|grok(\.com)?|poe\.com|qwen( chat)?|chat\.qwen\.ai|le chat( mistral ai)?|chat\.mistral\.ai|open webui|huggingchat|chat\.z\.ai|giga ?chat|giga\.chat|яндекс ?gpt|yandexgpt|алиса ai|alice ai|alice\.yandex\.ru");
        static readonly Regex Zeno = new Regex(@"\A(?:zeno\s*(?:[–—−‑‒‐―\-:|·•])\s*(?:study|trainer|practice|strategy)|(?:study|trainer|practice|strategy)\s*(?:[–—−‑‒‐―\-:|·•])\s*zeno|zeno\s*solver(?:\s*[–—\-|:]\s*(?:study|trainer|practice|strategy))?|(?:https?://)?(?:[a-z0-9-]+\.)*zenosolver\.com(?:[/?#]\S*)?)\z", Flags);
        static readonly Regex Study = Label(@"apex ?solver|(app\.)?gtowizard\.com|gto ?wizard( trainer)?|gto ?base(\.com)?|gto\+|dto poker|dto\.poker|dto trainer|poker ?snowie|pio ?solver|flopzilla|equilab|icmizer([ .]3|\.com)?|holdem ?resources( calculator|\.net)?|gto ?trainer|plo ?mastermind(\.com)?|poker ?coaching(\.com)?|upswing poker lab|bbz poker|poker ?tracker 4|hand2note|monker ?solver|simple ?postflop|preflop ?academy|poker ?trainer|poker ?ranger");
        static Regex Label(string options)
        {
            return new Regex(@"\A(?:https?://)?(?:www\.)?(?:" + options + @")(?:/[\w./-]*)?\z", Flags);
        }
        static readonly Regex Reading = new Regex(@"\b(news|article|blog|(?<!\bhand )review|tutorial|comparison|guide|wiki\w*|advert\w*|sponsored|forum|reddit|youtube|github(?! copilot\b)|download|install\w*|google search|search results|bing|twitter|explained|reviews|" +
            @"nachrichten|anleitung\w*|artikel|erklärt|vergleich|erfahrungsberichte?|werbung|was ist|suchergebnisse|google-suche|dokumentation|bewertungen?|herunterladen|" +
            @"not[ií]cias?|art[ií]culos?|artigos?|gu[ií]as?|reseñas?|avaliaç(?:ão|ões)|comparaci[oó]n|comparaç[aã]o|publicidad|publicidade|foro|fórum|descargar|baixar|documentaci[oó]n|documentaç[aã]o|" +
            @"c[oó]mo (?:usar|utilizar)|qu[eé] es|o que [eé]|buscar (?:con|en) google|b[uú]squeda de google|pesquisa google|resultados de (?:b[uú]squeda|pesquisa)|" +
            @"яндекс: нашлось|нашлось|результаты поиска|ads?|update|how to|what is|pricing|docs|documentation|новост\w*|стать[ия]\w*|реклам\w*|обзор\w*|скидк\w*|руководств\w*|обсуждени\w*|инструкци\w*|обновлен\w*|сравнени\w*|википеди\w*|форум\w*|поиск\w*|скачать|установ\w*|что такое|как пользоваться|блог)\b", Flags);
        static readonly Regex HandReview = new Regex(@"\bhand review\b", Flags);
        static readonly Regex Camel = new Regex(@"(?<=[\p{Ll}\d])(?=\p{Lu})|(?<=\p{Lu})(?=\p{Lu}\p{Ll})", RegexOptions.CultureInvariant);
        static readonly Regex Compounds = new Regex(@"\b(poker)(rechner|analyse|handanalyse|trainer|solver|assistent|statistik)\b", Flags);
        static readonly Regex Words = new Regex(@"\b(?:intelig[eê]ncia artificial|künstliche[rn]? intelligenz)\b|[\p{L}]+", RegexOptions.CultureInvariant);

        // Share the model's existing vocabulary across languages. Keep the original
        // words for the explanation. Neither a topic nor an action alone is enough.
        static string Feature(string word)
        {
            switch (word)
            {
                case "póker": case "póquer": case "pôquer": case "poquer": return "poker";
                case "rechner": case "calculadora": return "calculator";
                case "analyse": case "handanalyse": case "análisis": case "analisis": case "análise": case "analise": return "analysis";
                case "analizador": case "analisador": return "analyzer";
                case "entrenador": case "treinador": return "trainer";
                case "entrenamiento": case "treinamento": return "training";
                case "statistik": case "estadísticas": case "estatísticas": return "stats";
                case "ia": case "ki": case "inteligencia artificial": case "inteligência artificial":
                case "künstliche intelligenz": case "künstlicher intelligenz": case "künstlichen intelligenz": return "ai";
                case "assistent": case "assistentin": case "asistente": case "assistente": return "assistant";
                case "agente": return "agent";
                case "turnier": case "torneo": case "torneio": return "tournament";
                case "regeln": case "reglas": case "regras": return "rules";
                case "cliente": return "client";
                default: return word;
            }
        }

        // Обучающие строки составлены вручную. Классы: покерная аналитика, ИИ, обычные задачи.
        static readonly string[] Samples = {
            "poker calculator|poker win rate calculator|poker assistant|poker decision assistant|poker hand assistant|poker odds assistant|poker strategy assistant|" +
            "poker analysis|poker analysis tool|hand analysis solver|holdem hand analysis|poker advisor software|holdem advisor|poker betting advisor|ICM calc|poker hand solver|poker equity calculator|gto strategy solver|poker range trainer|holdem hand analyzer|poker odds calculator|icm push fold trainer|preflop ranges chart|postflop equity solver|poker gto coach|preflop decision assistant|poker hand analysis|poker gto training|poker hud stats|poker equity analyzer|holdem trainer|poker bot|poker strategy advisor|poker hand tracker|покерный тренажер диапазонов|калькулятор эквити покер|солвер покера раздач|покерный анализ раздач|анализатор покерных раздач|тренажер префлоп диапазонов|покерный калькулятор шансов|покер бот|расчет эквити раздачи|покерный помощник подсказки|тренер гто покер|чарты префлопа",
            "ai chat assistant|ai chat interface|ai chat platform|ai chat companion|ai chat online|ai chatbot|local llm chat|llm assistant|chat bot ai|language model inference|ai voice assistant|ai assistant studio|ai desktop assistant|ai virtual assistant|ai help assistant|ai conversation assistant|ai prompt playground|ai coding assistant|neural chat assistant|gpt chat client|local llm server|ai assistant|chat with llm|gpt chatbot assistant|ai agent|llm inference engine|чат с ии|ии помощник|нейросеть чат|нейронный ассистент|локальная языковая модель|ии ассистент чат|чат бот нейросеть|диалог с нейросетью|генеративный ии чат|ии агент|ии советник",
            "poker news|poker club|poker tournament|poker client|poker lobby|poker game|poker calendar|poker table|poker rules|poker tips|poker online|ai news|ai software|ai art|ai image editor|ai camera|ai driver|ai service|ai model|ai tools|ai article|chat client|video chat|chat window|game server|local server|local assistant|support assistant|update assistant|calculator|training schedule|fitness trainer|file manager|spreadsheet|browser|mail|weather|music|рабочий стол|покер клиент|новости покера|ии новости|покерный клуб|покер онлайн|игра в покер|правила покера|калькулятор|голосовой чат|помощник обновления|программа установки"
        };
        static IEnumerable<string> Tokens(string text)
        {
            string split = Camel.Replace(Regex.Replace(text, "chatgpt", "chatgpt", Flags), " ").ToLowerInvariant().Replace('ё', 'е');
            split = Compounds.Replace(split, "$1 $2");
            var unique = new HashSet<string>();
            foreach (Match m in Words.Matches(split))
                if (m.Length >= 2 && unique.Add(Feature(m.Value))) yield return m.Value;
        }
        // Мультиномиальный наивный Байес. Слова учитываются один раз на пример,
        // сглаживание Лапласа, равные априорные вероятности трёх классов.
        static readonly Dictionary<string, double[]> Weights = Train();
        static Dictionary<string, double[]> Train()
        {
            var totals = new int[3];
            var weights = new Dictionary<string, double[]>();
            for (int k = 0; k < Samples.Length; ++k)
                foreach (string sample in Samples[k].Split('|'))
                    foreach (string original in Tokens(sample))
                    {
                        string word = Feature(original);
                        if (!weights.ContainsKey(word)) weights[word] = new double[3];
                        weights[word][k]++;
                        totals[k]++;
                    }
            foreach (double[] row in weights.Values)
                for (int k = 0; k < 3; ++k)
                    row[k] = Math.Log((row[k] + 1) / (totals[k] + weights.Count));
            return weights;
        }
        // Ограничиваем ложные срабатывания. Один общий термин не даёт отметку.
        static readonly Regex[] Topic = {
            new Regex(@"^(poker|holdem|preflop|postflop|equity|gto|icm|покер\w*|раздач\w*|префлоп\w*|эквити|гто)$"),
            new Regex(@"^(ai|gpt|llm|neural|ии|нейросет\w*|нейронный|языковая)$")
        };
        static readonly Regex[] Function = {
            new Regex(@"^(bot|coach|calc|calculator|solver|trainer|training|hud|stats|analyzer|analysis|tracker|assistant|advisor|chart|подсказки|помощник|тренажер|калькулятор|анализ\w*|солвер|тренер|чарты|бот|расчет)$"),
            new Regex(@"^(chat|assistant|chatbot|playground|inference|agent|server|чат|ассистент|помощник|диалог|модель|агент|советник)$")
        };
        static Rule Note(Level level, string title, string why)
        {
            return new Rule { Level = level, Title = title, Why = why };
        }
        static Rule Predict(string text)
        {
            var score = new double[3];
            var topic = new string[2];
            var action = new string[2];
            foreach (string original in Tokens(text))
            {
                double[] w;
                string word = Feature(original);
                if (!Weights.TryGetValue(word, out w)) continue;
                for (int i = 0; i < 3; ++i) score[i] += w[i];
                for (int i = 0; i < 2; ++i)
                {
                    if (Topic[i].IsMatch(word)) topic[i] = original;
                    if (Function[i].IsMatch(word)) action[i] = original;
                }
            }
            int k = score[0] > score[1] ? 0 : 1;
            if (topic[k] == null || action[k] == null || score[k] - Math.Max(score[2], score[1-k]) < 0.9) return null;
            return Note(Level.Review, k == 0 ? I18n.T("Возможный анализ игры","Possible poker analysis") : I18n.T("Возможный ИИ","Possible AI tool"),
                I18n.T("Модель выделила слова «","Model matched “") + topic[k] + I18n.T("» и «","” and “") + action[k] + I18n.T("». Проверьте, есть ли игровые подсказки.","”. Check whether it provides live advice."));
        }
        static string Limit(string text)
        {
            return String.IsNullOrEmpty(text) ? "" : text.Substring(0, Math.Min(text.Length, 512)).Trim();
        }
        static Rule Classify(string text, bool tab)
        {
            if (text.Length == 0 || Reading.IsMatch(text)) return null;
            if (tab && Zeno.IsMatch(text))
                return Note(Level.Close, "Zeno Solver", I18n.T("Заголовок совпал с Zeno Solver. Закройте вкладку с расчётами до игры и повторите проверку.","The title matches Zeno Solver. Close the study tab before playing and check again."));
            foreach (string s in Sections.Split(text))
            {
                string label = s.Trim();
                if (Study.IsMatch(label) || Zeno.IsMatch(label))
                {
                    // "Hand Review" can mean the workspace itself or an article.
                    bool close = tab && !HandReview.IsMatch(text);
                    return Note(close ? Level.Close : Level.Review, I18n.T("Покерная аналитика","Poker analysis"),
                        close ? I18n.T("В заголовке указано название покерного инструмента. Закройте вкладку с расчётами или тренировкой до игры.","The title matches a poker tool. Close any calculations or training tabs before playing.")
                            : I18n.T("Название похоже на покерный инструмент. Проверьте, есть ли активные расчёты или тренировка.","The name resembles a poker tool. Check for active calculations or training."));
                }
                if (Ai.IsMatch(label))
                    return Note(Level.Review, I18n.T("ИИ-помощник","AI assistant"), I18n.T("Название совпало с ИИ-сервисом. Проверьте, открыт ли чат, и закройте его перед игрой.","The name matches an AI service. Check for an open chat and close it before playing."));
            }
            return Predict(text);
        }
        internal static bool IsArticle(string text) { return Reading.IsMatch(Limit(text)); }
        public static Rule Tab(string title)
        {
            return Classify(Limit(title), true) ?? Note(Level.Other, I18n.T("Вкладка","Tab"), I18n.T("В заголовке нет явных признаков. Содержимое страницы не проверялось.","The title has no clear match. Page content was not inspected."));
        }
        public static Rule Unknown(Proc p)
        {
            if (p == null) return null;
            string name = Limit(p.Name);
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
            Rule r = Classify(Limit(p.Product), false) ?? Classify(name, false) ?? Classify(Limit(p.Description), false);
            if (r != null) return r;
            string path = (p.Path ?? "").Replace('/', '\\');
            int end = path.LastIndexOf('\\');
            if (end <= 0) return null;
            int start = path.LastIndexOf('\\', end - 1) + 1;
            return Classify(Limit(path.Substring(start, end - start)), false);
        }
    }
}



