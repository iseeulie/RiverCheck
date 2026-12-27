using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

namespace RiverCheck
{
    public static class I18n
    {
        public static bool Dark;
        public static readonly string[] Codes={"en","de","es","pt-BR","ru"};
        public static readonly string[] NativeNames={"English","Deutsch","Español","Português (Brasil)","Русский"};
        static string language="ru";
        static Dictionary<string,string> translations=new Dictionary<string,string>();
        public static string Language {
            get {return language;}
            set {
                string code=Array.IndexOf(Codes,value)<0?"en":value;
                var pairs=new Dictionary<string,string>(StringComparer.Ordinal);
                if(code!="ru" && code!="en") {
                    var english=Read("en");var locale=Read(code);
                    if(english.Count!=locale.Count)throw new InvalidDataException("Locale size mismatch.");
                    foreach(var entry in english) pairs.Add(entry.Value,locale[entry.Key]);
                }
                translations=pairs;language=code;
            }
        }
        // Legacy classifiers take a binary switch for their Russian source strings.
        public static bool English { get{return language!="ru";} set{Language=value?"en":"ru";} }
        static Dictionary<string,string> Read(string code) {
            var result=new Dictionary<string,string>(StringComparer.Ordinal);
            using(var stream=typeof(I18n).Assembly.GetManifestResourceStream("RiverCheck.Lang."+code))
            using(var reader=new StreamReader(stream,System.Text.Encoding.UTF8,true)) {
                string line;
                while((line=reader.ReadLine())!=null){
                    if(line.Length==0)continue;
                    int separator=line.IndexOf('\t');
                    if(separator<1 || separator==line.Length-1) throw new InvalidDataException("Malformed locale.");
                    result.Add(line.Substring(0,separator),line.Substring(separator+1).Trim());
                }
            }
            return result;
        }
        public static string Translate(string en) {
            if(language=="ru" || language=="en" || String.IsNullOrEmpty(en))return en;
            string key=en.Trim(),value;
            if(!translations.TryGetValue(key,out value))return en;
            int start=en.Length-en.TrimStart().Length;
            return en.Substring(0,start)+value+en.Substring(start+key.Length);
        }
        public static string T(string ru,string en) { return English ? Translate(en) : ru; }
        static readonly string Settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RiverCheck","appearance.txt");
        public static void Load()
        {
            Language="en";Dark=false;
            try {
                if (!File.Exists(Settings) || new FileInfo(Settings).Length > 32) return;
                string[] options = File.ReadAllText(Settings).Trim().Split(' ');
                if (options.Length==2 && (options[1]=="dark" || options[1]=="light")) {
                    Language=options[0]; Dark=options[1]=="dark";
                }
            } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
        public static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Settings));
            File.WriteAllText(Settings, Language + (Dark ? " dark" : " light"));
        }
        static readonly Dictionary<string,string> EnglishText = new Dictionary<string,string> {
            {"Солвер и расчёты","Solvers and calculators"},
            {"Сохраните расчёты и выйдите из программы до открытия лобби. Она может подсказывать решения по раздаче.","Save your calculations and quit before opening the lobby. These tools may suggest decisions during a hand."},
            {"Статистика и HUD","Statistics and HUD"},
            {"Выйдите из трекера и отключите внешнюю статистику поверх стола. Проверьте, что сбор раздач остановлен.","Exit the tracker and turn off table overlays. Check that hand collection has stopped."},
            {"Управление столами","Table management"},
            {"Проверьте функции раскладки. Отключите автоматическую посадку, выбор соперников и действия за игрока.","Check layout features. Turn off automatic seating, opponent selection and actions on your behalf."},
            {"ИИ-помощник","AI assistant"},
            {"Сохраните работу и выйдите из помощника. Не передавайте ему текущие раздачи или изображение стола.","Save your work and exit the assistant. Keep live hands and table images private."},
            {"Браузер","Browser"},
            {"Проверьте вкладки с чартами, тренажёрами, солверами и ИИ. Содержимое вкладок не проверяется.","Check for charts, trainers, solvers and AI tools in your tabs. RiverCheck does not inspect page content."},
            {"Общение и звонки","Chat and calls"},
            {"Проверьте демонстрацию экрана и доступ зрителей. Не обсуждайте действия за столом во время раздачи.","Check screen sharing and viewer access. Avoid discussing live decisions during a hand."},
            {"VPN и прокси","VPN and proxy"},
            {"Проверьте подключение и ограничения по местоположению. Один процесс не доказывает, что трафик идёт через VPN.","Check your connection and location restrictions. A running app alone cannot confirm whether traffic goes through a VPN."},
            {"Мышь и клавиатура","Mouse and keyboard"},
            {"Проверьте профиль и встроенную память устройства. Отключите игровые макросы и повторяющиеся нажатия.","Check your profile and onboard memory. Disable gameplay macros and repeated clicks."},
            {"Покерный тренажёр","Poker trainer"},
            {"Закройте тренажёр и таблицы решений до игры. Проверьте также открытые страницы обучения.","Close the trainer and any strategy charts. Check open study pages as well."},
            {"Покерная автоматизация","Poker automation"},
            {"Имя похоже на инструмент автоматической игры или подсказок. Проверьте программу и выйдите из неё до игры.","The name suggests automation or live advice. Check what it does and quit before playing."},
            {"Проверьте назначение запущенного скрипта. Если он не нужен, сохраните результаты и завершите его.","Check the running script. Save your work and stop it if you no longer need it."},
            {"Макросы и кликеры","Macros and clickers"},
            {"Проверьте сценарии и горячие клавиши. Остановите автоматические клики, серии нажатий и действия за игрока.","Check scripts and hotkeys. Stop automatic clicks, keystroke sequences and actions on your behalf."},
            {"Удалённый доступ","Remote access"},
            {"Проверьте активные подключения. Завершите удалённый просмотр и управление компьютером перед игрой.","Check active connections. End remote viewing and control sessions before playing."},
            {"Захват экрана","Screen capture"},
            {"Проверьте, идёт ли запись или трансляция. Остановите ненужный захват стола и частный показ экрана.","Check for recordings or live streams. Stop unnecessary table capture and screen sharing."},
            {"Оверлей и повторы","Overlays and replays"},
            {"Проверьте, что отображается поверх стола. Отключите ненужные виджеты, запись и мгновенные повторы.","Check overlays on the table. Turn off unnecessary widgets, recording and instant replays."},
            {"Виртуальная среда","Virtual environment"},
            {"Проверьте, где запущен клиент. Уточните ограничения на игру в виртуальной машине или эмуляторе.","Check where the client runs and whether play in a VM or emulator is allowed."},
            {"Панель YASB","YASB bar"},
            {"Панель может использовать встроенный Python. Для сеанса без Python выйдите из неё через меню.","The bar may use embedded Python. To play without Python, exit via its menu."},
            {"Служба приложения","Application service"},
            {"Служба может работать отдельно от чата. Проверьте само приложение, оставьте службу без изменений.","This service can run separately from the chat app. Check the app itself and leave the service running."},
            {"Встроенный Python","Embedded Python"},
            {"Загружена библиотека Python. Если хотите играть без Python, сохраните работу и выйдите из программы.","A Python library is loaded. To play without Python, save your work and quit the app."},
            {"Скрипты и команды","Scripts and commands"},
            {"Уточните, какую задачу выполняет процесс. Остановите скрипты, которые анализируют стол или управляют игрой.","Check what the process does. Stop scripts that analyze tables or control play."},
            {"Окно приложения","Application window"},
            {"Специального правила нет. Проверьте, что в окне нет подсказок и таблиц решений.","No matching rule. Check the window for live assistance and charts."},
            {"Другой процесс","Other process"},
            {"Имя не совпало с перечнем. Не завершайте незнакомые системные процессы.","No matching name. Leave unfamiliar system processes running."},
            {"Служба Codex Sandbox","Codex Sandbox service"},
            {"Диспетчер задач","Task Manager"},
            {"Блокнот","Notepad"},
            {"Командная строка","Command Prompt"},
            {"Проводник Windows","File Explorer"}
        };
        public static string Display(string ru) {
            string en;
            return English && EnglishText.TryGetValue(ru,out en) ? Translate(en) : ru;
        }
        public static string Network(string value) {
            if (!English || String.IsNullOrEmpty(value)) return value;
            return value.Replace("Активных VPN-адаптеров по известным признакам не видно.",Translate("No matching active VPN adapter found."))
                .Replace("Активных адаптеров с признаками VPN — ",Translate("Active VPN-like adapters: "))
                .Replace("Состояние VPN-адаптеров неизвестно.",Translate("VPN adapter status unavailable."));
        }
    }
}
