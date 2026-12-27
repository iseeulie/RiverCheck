using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RiverCheck
{
    public static class Policy
    {
        static readonly string markFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RiverCheck","marks.txt");
        static readonly HashSet<string> marks=ReadMarks();
        static HashSet<string> ReadMarks(){
            try { if(File.Exists(markFile) && new FileInfo(markFile).Length < 262144)
                return new HashSet<string>(File.ReadAllLines(markFile),StringComparer.Ordinal); }
            catch(IOException){} catch(UnauthorizedAccessException){}
            return new HashSet<string>(StringComparer.Ordinal);
        }
        public static bool Marked(string key){return marks.Contains(key);}
        public static void Toggle(string key){
            var next=new HashSet<string>(marks,StringComparer.Ordinal);
            if(!next.Remove(key))next.Add(key);
            Directory.CreateDirectory(Path.GetDirectoryName(markFile));
            File.WriteAllLines(markFile, next);
            marks.Clear();marks.UnionWith(next);
        }
        // Individual installations may list additional absolute paths, one per line.
        // Only unclassified applications are marked for manual review.
        static readonly HashSet<string> local = LoadPersonal();
        static HashSet<string> LoadPersonal()
        {
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RiverCheck", "review.txt");
                if (File.Exists(file) && new FileInfo(file).Length < 131072)
                    foreach (string line in File.ReadAllLines(file))
                    {
                        string name = line.Trim();
                        if (name.Length > 6 && name[1] == ':' && name[2] == '\\' && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) paths.Add(name);
                    }
            } catch (IOException) {} catch (UnauthorizedAccessException) {}
            return paths;
        }
        public static Rule Match(Proc p)
        {
            var r = Rules.Match(p);
            if (r.Level == Level.Other && !String.IsNullOrEmpty(p.Path) && local.Contains(p.Path)
                && !Rules.IsRoom(p) && !p.Path.StartsWith(Environment.SystemDirectory + "\\",StringComparison.OrdinalIgnoreCase)
                && !p.Path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\",StringComparison.OrdinalIgnoreCase))
                return new Rule { Title=p.Name, Level=Level.Review, Why=I18n.T("Программа из вашего личного списка. Решите, нужно ли закрыть её перед сессией.","This app is on your personal checklist. Decide whether to close it before playing.") };
            if (Rules.IsRoom(p) || (!p.Owned && !p.HasWindow)) return r;
            if (p.Owned && p.Python && r.Level > Level.Review)
                return new Rule { Level=Level.Review, Title=I18n.Display("Встроенный Python"),
                    Why=I18n.T("Найдена библиотека Python. Проверьте расширения и сценарии приложения. Для сеанса без Python сохраните работу и закройте его.",
                    "A Python library is loaded. Check app extensions and scripts. To play without Python, save your work and quit the app.") };
            if (p.Owned && r.Level > Level.Review && p.Modules != null) {
                string module = p.Modules.FirstOrDefault(x=>Regex.IsMatch(x,@"^(autohotkey|autoitx3|hand2note|h2n|pokertracker4hud|jurojin|teamviewer_desktop|(?:lib)?llama)",RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
                if (!String.IsNullOrEmpty(module)) return new Rule { Level=Level.Review,
                    Title=I18n.T("Библиотека в памяти","Loaded library"),
                    Why=I18n.T("Найден модуль ","Detected module ")+module+I18n.T(". Проверьте его назначение. Загрузка библиотеки не доказывает, что её функции используются.",". Check what it does. Loading a library does not establish that its features are active.") };
            }
            if (r.Level!=Level.Other) return r;
            if (p.Owned && !String.IsNullOrWhiteSpace(p.Description) && p.Description.Length<=160) {
                var match=Rules.Match(new Proc {Name=p.Description.Trim()});
                if (match.Level<=Level.Review)
                    return new Rule {Level=Level.Review,Title=match.Title,Why=I18n.T("Совпало описание файла. Уточните назначение программы. ","The file description matched. Check what this program does. ")+match.Why};
            }
            return Updates.Match(p,I18n.English) ?? Classifier.Unknown(p) ?? r;
        }
        public static Rule Tab(string title)
        {
            Rule rule=Classifier.Tab(title);
            return rule.Level==Level.Other && !Classifier.IsArticle(title) ? (Updates.Tab(title,I18n.English) ?? rule) : rule;
        }
    }
}
