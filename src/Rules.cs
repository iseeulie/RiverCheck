using System;
using System.Text.RegularExpressions;

namespace RiverCheck
{
    // Эвристики для снимка, без доступа к окнам, файлам, сети или самим процессам.
    public static class Rules
    {
        const RegexOptions Flags = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        static Regex Names(string alternatives)
        {
            return new Regex(@"\A(?:" + alternatives + @")\z", Flags);
        }
        static Regex Folders(string alternatives)
        {
            return new Regex(@"\\(?:" + alternatives + @")\\", Flags);
        }
        static string Name(Proc p)
        {
            string n = p.Name ?? "";
            return n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? n.Substring(0, n.Length - 4) : n;
        }
        static string Location(Proc p) { return (p.Path ?? "").Replace('/', '\\'); }

        // Техническая проверка для пропуска чтения модулей при работающем клиенте.
        static readonly Regex Clients = Names(@"ggnet|pokerok|покерок|ggpoker(launcher)?|gglaunch|coinpoker( bridge)?|poker|888poker|pacificpoker|pokerstars(eu|fr|es|uk)?|pokerstarsupdate|partypoker|winamax( poker)?|acr ?poker|americas ?cardroom|black ?chip ?poker|bovada ?poker|ignition ?casino|ignition ?poker|pokerking|wpnclient|titan ?poker|unibet ?poker|clubgg|pppoker|pokerbros|pokerdom|redstar ?poker|chico ?poker|betonline ?poker");
        static readonly Regex ClientDirs = Folders(@"pokerok|покерок|ggpoker|coinpoker|pacificpoker|888poker|pokerstars(\.[a-z]{2,3})?|partypoker|winamax|acr ?poker|americas cardroom|black chip poker|bovada poker|ignition casino|titan poker|unibet poker|clubgg|pppoker|pokerdom");
        static readonly Regex ClientParts = Names(@"launcher|loader|client|qtwebengineprocess|updater|update|pokerclient");
        public static bool IsRoom(Proc p)
        {
            string name = Name(p);
            return Clients.IsMatch(name) || Clients.IsMatch((p.Product ?? "").Trim())
                || (ClientParts.IsMatch(name) && ClientDirs.IsMatch(Location(p)));
        }

        sealed class Category
        {
            internal readonly Regex Pattern;
            readonly Level level;
            readonly string title, why;

            internal Category(Level level, string title, string why, string pattern)
            {
                Pattern = Names(pattern);
                this.level = level;
                this.title = title;
                this.why = why;
            }
            internal Rule Describe() { return Note(level, title, why); }
        }

        static readonly Category Solver = new Category(Level.Close, "Солвер и расчёты",
            "Сохраните расчёты и выйдите из программы до открытия лобби. Она может подсказывать решения по раздаче.",
            @"apex ?solver|zeno ?solver|hrc|holdem ?resources( ?calculator)?|equilab|pokerstrategy\.com equilab|power-?equilab|pokerstove|gto ?wizard( desktop)?|gto ?base|gto\+|gtoplus|pioviewer|piosolver[0-9a-z._ -]*|monker ?solver|icmizer[0-9. ]*|flopzilla( ?pro)?|simple ?postflop|simple ?preflop( ?holdem)?|simple ?three ?way|simple ?omaha|pro ?poker ?tools|omaha ?oracle|holdem ?lab|odds ?oracle|poker ?cruncher|poker ?ranger[ 2]*|poker ?equity ?calculator|gto ?solver|preflop ?solver");
        static readonly Category Tracker = new Category(Level.Close, "Статистика и HUD",
            "Выйдите из трекера и отключите внешнюю статистику поверх стола. Проверьте, что сбор раздач остановлен.",
            @"hand2note[0-9. ]*|h2n(host|coinpoker(desktop)?|pacific|pokerstars|wpn|ipoker|clubgg|888|gg|importer|hud|partypoker|chico|winamax)|pokercraft2hand2note|pokertracker[ 4]*(hud)?|poker ?copilot|holdem ?manager[ 0-9]*|hm[23](hud)?|drivehud[0-9. ]*|sharkscope( desktop| hud)?|poker ?indicator|holdem ?indicator|tournament ?indicator|omaha ?indicator|fpdb|free poker database|poker ?office|poker ?analytics|poker ?hud|smart ?hud|poker ?tracker ?hud|hand ?history ?converter");
        static readonly Category Organizer = new Category(Level.Review, "Управление столами",
            "Проверьте функции раскладки. Отключите автоматическую посадку, выбор соперников и действия за игрока.",
            @"jurojin([. ]?(poker|desktop|launcher|hud|updater))?|starscaption|888caption|ggcaption|coincaption|partycaption|intuitive ?tables|lobbyze|table ?ninja[ 2]*|table ?tamer|stack ?and ?tile|poker ?ninja|placemint|table ?optimizer|poker ?planner|poker ?shortcuts");
        static readonly Category Assistant = new Category(Level.Review, "ИИ-помощник",
            "Сохраните работу и выйдите из помощника. Не передавайте ему текущие раздачи или изображение стола.",
            @"(openai[. ])?chatgpt([- ]desktop)?|codex|codex-code-mode-host|codex-computer-use-swift|codex-app-server|codex-exec|codex-command-runner|codex-windows-sandbox|openai[. ]codex|(google )?antigravity|" +
            @"(anthropic[. ])?claude([- ]?(desktop|code|cowork))?|cursor( agent)?|ollama([- ]?app|_llama_server)?|llama[-_](cli|server)|lm ?studio([- ]helper)?|lms-server|" +
            @"(microsoft[. ](365 )?|github[. ])?copilot([- ]?(chat|cli|app))?|ms-copilot|(google )?gemini([- ]?cli)?|windsurf|gpt4all(-chat)?|perplexity( ai)?|deep[- ]?seek|open[- ]?webui|" +
            @"jan( ai)?|msty( studio)?|cherry ?studio|aider|qwen([- ]?code)?|grok|deep[- ]?chat|anything[- ]?llm( desktop)?|poe|open[- ]?code([- ]?desktop)?|chatbox( ai)?|lobe[- ]?chat|koboldcpp|text-generation-webui|pinokio|cline|localai|tabby-server|flowith|openclaw");
        static readonly Category Browser = new Category(Level.Info, "Браузер",
            "Проверьте вкладки с чартами, тренажёрами, солверами и ИИ. Содержимое вкладок не проверяется.",
            @"chrome|google chrome|brave( browser)?|firefox|mozilla firefox|msedge|microsoft edge|browser|opera( gx)?|vivaldi|waterfox|yandex( browser)?|arc|zen( browser)?|chromium|opera_gx|librewolf|tor ?browser|floorp|palemoon|thorium|maxthon");
        static readonly Category Chat = new Category(Level.Info, "Общение и звонки",
            "Проверьте демонстрацию экрана и доступ зрителей. Не обсуждайте действия за столом во время раздачи.",
            @"telegram( desktop)?|ayugram|kotatogram|max|discord(ptb|canary)?|whatsapp|viber|signal|slack|element|zoom( workplace)?|teams|ms-teams|microsoft teams|messenger|skype|wechat|mattermost|vk|icq|unigram|webex|teamspeak(_win(32|64))?|ts3client_win(32|64)|mumble|guilded|line|twitch|revolt");
        static readonly Category Vpn = new Category(Level.Info, "VPN и прокси",
            "Проверьте подключение и ограничения по местоположению. Один процесс не доказывает, что трафик идёт через VPN.",
            @"sotavpn|sota ?connect|kittend|mullvad(-daemon| vpn)?|amnezia(vpn|wg)?|proton ?vpn.*|openvpn.*|wireguard.*|tor|cloudflared|v2ray.*|sing-box|tailscale.*|warp-svc|cloudflare warp|outline|hidemy\.name.*|nekoray|nordvpn.*|surfshark.*|expressvpn.*|adguardvpn.*|veepn.*|xray|nekobox|zerotier-one.*|hiddify|psiphon3|clash(-verge)?|windscribe.*|pia-client|shadowsocks|forticlient|vpnui|vpnagent|tunnelbear|cyberghost.*|ivpn.*|softether vpn client");
        static readonly Category Mouse = new Category(Level.Info, "Мышь и клавиатура",
            "Проверьте профиль и встроенную память устройства. Отключите игровые макросы и повторяющиеся нажатия.",
            @"lghub.*|logi_lamparray_service.*|logioptions.*|logitech g hub|lcore|icue|razer ?synapse.*|steelseries(gg|engine| gg).*|glorious core|armourycrate|hyperx ngenuity|roccat swarm");

        static readonly Category[] Known = {
            Solver, Tracker, Organizer,
            new Category(Level.Close, "Покерный тренажёр",
                "Закройте тренажёр и таблицы решений до игры. Проверьте также открытые страницы обучения.",
                @"poker ?snowie|dto ?poker|gto ?trainer|simple ?gto ?trainer|poker ?trainer|preflop ?trainer|postflop ?trainer|plo ?trainer|plo ?mastermind|poker ?fighter|gto ?wizard ?trainer|poker ?coaching|raise ?your ?edge|poker ?strategy ?equilator"),
            new Category(Level.Close, "Покерная автоматизация",
                "Имя похоже на инструмент автоматической игры или подсказок. Проверьте программу и выйдите из неё до игры.",
                @"openholdem|open ?holdem ?bot|poker ?bot|holdem ?bot|poker ?rta|poker ?advisor|poker ?assistant|poker ?brain|poker ?decision ?engine|poker ?autoplayer"),
            Assistant,
            new Category(Level.Review, "Python",
                "Проверьте назначение запущенного скрипта. Если он не нужен, сохраните результаты и завершите его.",
                @"python(w|t|wt)?([0-9]+(\.[0-9]+)*)?(w|t|_d)?|py|pyw|pypy[0-9.]*w?|ipython[0-9.]*|jupyter(-lab|-notebook|-console|-server|-kernel|-run|-nbclassic)?|pythonservice|python launcher|pythonw? interpreter|anaconda navigator"),
            new Category(Level.Review, "Макросы и кликеры",
                "Проверьте сценарии и горячие клавиши. Остановите автоматические клики, серии нажатий и действия за игрока.",
                @"autohotkey(32|64|u32|u64|a32|ux)?(_uia?)?|autoit3(_x64)?|auto ?clicker|op ?auto ?clicker|macro ?recorder|pulover(s macro creator)?|hvk(cm(64)?)?|hot virtual keyboard|xmousebuttoncontrol|x-mouse button control|tinytask|jitbit macro recorder|macrocreator|macro ?express|clickermann|gs ?auto ?clicker|rewasd|keyran|mouserecorder|actiona|powerautomate|pad\.console\.host"),
            new Category(Level.Review, "Удалённый доступ",
                "Проверьте активные подключения. Завершите удалённый просмотр и управление компьютером перед игрой.",
                @"anydesk|teamviewer(_desktop|_service|qs|host)?|rustdesk|runtimebroker_rustdesk|tvnserver|winvnc(4)?|vnc(server|viewer)|tightvnc|parsecd?|supremo|mstsc|msrdc|radmin|anyviewer|quickassist|awesun|ultraviewer(_desktop)?|splashtop|remoting_host|sunshine|moonlight|dwagent|aeroadmin|jump desktop|screenconnect\.clientservice|remote utilities|rutview|mstscax|chrome remote desktop|remote desktop connection|nomachine|nxplayer|nxserver|logmein|remotepc"),
            new Category(Level.Review, "Захват экрана",
                "Проверьте, идёт ли запись или трансляция. Остановите ненужный захват стола и частный показ экрана.",
                @"obs(32|64| studio)?|bdcam(64)?|bandicam|ow-obs|sharex|streamlabs obs|streamlabs desktop|fraps|snippingtool|camtasia(recorder)?|screenrec|loom|xsplit\.core|xsplit broadcaster|medal|flashback recorder|action!|movavi screen recorder|oCam|icecreamscreenrecorder|zight|lightshot|greenshot"),
            new Category(Level.Review, "Оверлей и повторы",
                "Проверьте, что отображается поверх стола. Отключите ненужные виджеты, запись и мгновенные повторы.",
                @"overwolf(\.(launcher|browser|helper|overlay|crashhandler))?|nvidia (share|overlay)|gamebar|gamebarftserver|gamebarpresencewriter|rtss|radeonsoftware|amdow|gameoverlayui|nvidia shadowplay"),
            new Category(Level.Review, "Виртуальная среда",
                "Проверьте, где запущен клиент. Уточните ограничения на игру в виртуальной машине или эмуляторе.",
                @"vmware(-vmx)?|virtualbox(vm)?|vboxheadless|vmconnect|windowssandbox(client)?|hd-player|bluestacks|dnplayer|ldplayer|nox|memu|qemu-system-(x86_64|i386|aarch64)"),
            new Category(Level.Review, "Панель YASB",
                "Панель может использовать встроенный Python. Для сеанса без Python выйдите из неё через меню.",
                @"yasb|yasbc|yasb_themes|yasb_cloud|yasb reborn"),
            new Category(Level.Info, "Служба приложения",
                "Служба может работать отдельно от чата. Проверьте само приложение, оставьте службу без изменений.",
                @"codex-windows-sandbox-service"),
            Browser, Chat, Mouse, Vpn
        };

        static readonly Regex Parts = Names(@"launcher|server|javaw?|update|updater|helper|electron|app");
        static readonly Regex SolverDirs = Folders(@"holdemresources|monkersolver|icmizer|piosolver|zenosolver|gtowizard");
        static readonly Regex TrackerDirs = Folders(@"hand2note( [0-9]+)?|pokercraft2hand2note|pokertracker 4|holdem manager 3|drivehud( 2)?");
        static readonly Regex OrganizerDirs = Folders(@"jurojin|intuitivetables|table ninja");
        static readonly Regex AiDirs = Folders(@"openai\.codex[^\\]*|codex-runtimes|@openai\\codex|chatgpt|codex\\app|\.codex|claude|ollama|lm studio");
        static readonly Regex Script = Names(@"node|node_repl|nodejs|pwsh|powershell(_ise)?|bun|deno|uv|uvx|wscript|cscript|javaw?|perl|ruby|wsl|bash|julia|rscript|lua(5[1-4])?|node\.js( javascript runtime)?");

        static Rule Note(Level level, string title, string why)
        {
            return new Rule { Level = level, Title = I18n.Display(title), Why = I18n.Display(why) };
        }
        internal static bool IsVpn(Proc p) { return Vpn.Pattern.IsMatch(Name(p)) || Vpn.Pattern.IsMatch((p.Product ?? "").Trim()); }
        public static Rule Match(Proc p)
        {
            string n = Name(p), path = Location(p), product = (p.Product ?? "").Trim();
            // Сначала точное имя программы, затем вспомогательный процесс в известном каталоге.
            foreach (var c in Known)
                if (c.Pattern.IsMatch(n)) return c.Describe();
            if (Parts.IsMatch(n))
            {
                if (SolverDirs.IsMatch(path)) return Solver.Describe();
                if (TrackerDirs.IsMatch(path)) return Tracker.Describe();
                if (OrganizerDirs.IsMatch(path)) return Organizer.Describe();
            }
            if ((Script.IsMatch(n) || Parts.IsMatch(n)) && AiDirs.IsMatch(path)) return Assistant.Describe();
            if (product.Length > 0 && product.Length <= 160)
            {
                foreach (var c in Known)
                    if (c.Pattern.IsMatch(product)) return c.Describe();
            }
            if (p.Python)
                return Note(Level.Review, "Встроенный Python", "Загружена библиотека Python. Если хотите играть без Python, сохраните работу и выйдите из программы.");
            if (Script.IsMatch(n) || Script.IsMatch(product))
                return Note(Level.Review, "Скрипты и команды", "Уточните, какую задачу выполняет процесс. Остановите скрипты, которые анализируют стол или управляют игрой.");
            if (p.HasWindow)
                return Note(Level.Other, "Окно приложения", "Специального правила нет. Проверьте, что в окне нет подсказок и таблиц решений.");
            return Note(Level.Other, "Другой процесс", "Имя не совпало с перечнем. Не завершайте незнакомые системные процессы.");
        }
    }
}

