// Проєкт: Library (тема 1 — Бібліотека)
// Автор: Бєлєцький Артем

using System;
using System.Text;
using System.IO;
using System.Globalization;

namespace Library
{
    internal class Program
    {
        // Довідник жанрів: паралельні масиви, як і для книг
        const int CatCapacity = 20;
        static int[] catIds = new int[CatCapacity];         // код жанру (призначає програма)
        static string[] catNames = new string[CatCapacity]; // назва
        static bool[] catActive = new bool[CatCapacity];    // чи активний
        static int catCount = 0;   // скільки позицій у довіднику
        static int nextCatId = 1;  // наступний код

        // Стовпці зведеної таблиці: періоди видання книги
        const int PeriodCount = 4;
        static string[] periodNames = { "до 1900", "1900–1949", "1950–1999", "2000+" };
        const string Separator = ";"; // кома в українському Excel — десятковий роздільник

        // Користувачі: третя сутність застосунку
        const int UserCapacity = 20;
        static int[] userIds = new int[UserCapacity];
        static string[] logins = new string[UserCapacity];
        static int[] hashes = new int[UserCapacity];          // відбиток пароля, не сам пароль
        static string[] fullNames = new string[UserCapacity];
        static string[] roles = new string[UserCapacity];     // "користувач" або "адміністратор"
        static bool[] userActive = new bool[UserCapacity];
        static int userCount = 0;
        static int nextUserId = 1;
        static int currentUser = -1;  // індекс того, хто зараз у системі
        static bool hasUnsavedChanges = false;  // чи є зміни, яких немає у файлах
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            EnsureFirstAdmin();

            // Сховище книг: по масиву на кожне поле, усі однакової довжини.
            // Книга номер i — це значення з індексом i в кожному масиві.
            const int capacity = 100;

            int[] ids = new int[capacity];            // інвентарний номер (призначає програма)
            string[] titles = new string[capacity];   // назва
            string[] authors = new string[capacity];  // автор
            int[] years = new int[capacity];          // рік видання
            int[] genreCodes = new int[capacity];     // код жанру з довідника
            int[] copies = new int[capacity];         // кількість примірників
            bool[] issued = new bool[capacity];       // чи видана зараз

            int count = 0;   // скільки комірок зайнято
            int nextId = 1;  // наступний інвентарний номер

            LoadAll(ids, titles, authors, years, genreCodes, copies, issued,
                    ref count, ref nextId, capacity);

            currentUser = ShowLoginScreen();
            if (currentUser == -1)
            {
                return;
            }

            bool running = true;

            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        PrintBooks(ids, titles, authors, years, genreCodes, copies, issued, count);
                        Pause();
                        break;
                    case "2":
                        AddBook(ids, titles, authors, years, genreCodes, copies, issued,
                                ref count, ref nextId, capacity);
                        Pause();
                        break;
                    case "3":
                        SearchMenu(ids, titles, authors, years, genreCodes, copies, issued, count);
                        Pause();
                        break;
                    case "4":
                        EditBook(ids, titles, authors, years, genreCodes, copies, issued, count);
                        Pause();
                        break;
                    case "5":
                        DeleteBook(ids, titles, authors, years, genreCodes, copies, issued, ref count);
                        Pause();
                        break;
                    case "6":
                        SummaryMenu(ids, years, genreCodes, copies, issued, count);
                        Pause();
                        break;
                    case "7":
                        SaveAll(ids, titles, authors, years, genreCodes, copies, issued, count);
                        Pause();
                        break;
                    case "8":
                        LoadAll(ids, titles, authors, years, genreCodes, copies, issued,
                                ref count, ref nextId, capacity);
                        Pause();
                        break;
                    case "9":
                        ExportCsv(ids, titles, authors, years, genreCodes, copies, issued, count);
                        Pause();
                        break;
                    case "10":
                        FillDemoGenres();
                        FillDemoBooks(ids, titles, authors, years, genreCodes, copies, issued,
                                      ref count, ref nextId, capacity);
                        Pause();
                        break;
                    case "11":
                        GenreMenu();
                        Pause();
                        break;
                    case "12":
                        RunCharStats();
                        Pause();
                        break;
                    case "13":
                        ChangePassword();
                        Pause();
                        break;
                    case "14":
                        ImportMenu(ids, titles, authors, years, genreCodes, copies, issued,
                                   ref count, ref nextId, capacity);
                        Pause();
                        break;
                    case "0":
                        if (hasUnsavedChanges)
                        {
                            if (ReadYesNo("Є незбережені зміни. Зберегти перед виходом"))
                            {
                                SaveAll(ids, titles, authors, years, genreCodes, copies, issued, count);
                            }
                        }
                        running = false;
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню. Пункти адміністратора видно лише йому,
        // але справжній захист — у самих методах (DenyIfNotAdmin), а не тут.
        static void ShowMenu()
        {
            Console.WriteLine($"=== Бібліотека ({fullNames[currentUser]}, {roles[currentUser]}) ===");
            Console.WriteLine("1 — показати всі книги");
            Console.WriteLine("3 — знайти");
            Console.WriteLine("6 — зведена таблиця");
            Console.WriteLine("12 — дослід кодів символів");
            Console.WriteLine("13 — змінити пароль");

            if (IsAdmin())
            {
                Console.WriteLine("2 — додати книгу");
                Console.WriteLine("4 — змінити");
                Console.WriteLine("5 — видалити");
                Console.WriteLine("7 — зберегти у файл");
                Console.WriteLine("8 — завантажити з файлу");
                Console.WriteLine("9 — експорт у CSV");
                Console.WriteLine("10 — заповнити готовими записами");
                Console.WriteLine("11 — довідник жанрів");
                Console.WriteLine("14 — імпорт із CSV");
            }

            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Пауза перед поверненням у меню
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Питає ціле число в межах [min; max], доки не отримає прийнятне
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write($"{prompt}: ");
                string text = Console.ReadLine() ?? "";

                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }

        // Питає непорожній текст не довший за maxLength, доки не отримає прийнятний
        static string ReadText(string prompt, int maxLength)
        {
            while (true)
            {
                Console.Write($"{prompt}: ");
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                {
                    Console.WriteLine("Помилка: значення не може бути порожнім.");
                    continue;
                }
                if (text.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: не більше {maxLength} символів.");
                    continue;
                }
                return text;
            }
        }

        // Те саме, але з перевіркою мінімальної довжини
        static string ReadText(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                string text = ReadText(prompt, maxLength);

                if (text.Length < minLength)
                {
                    Console.WriteLine($"Треба щонайменше {minLength} символи.");
                    continue;
                }

                return text;
            }
        }

        // Питає «так» або «ні», доки не отримає одну з цих відповідей
        static bool ReadYesNo(string prompt)
        {
            while (true)
            {
                Console.Write($"{prompt} (так/ні): ");
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text == "так") return true;
                if (text == "ні") return false;
                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // Прибирає пробіли по краях і стискає подвійні пробіли всередині
        static string Normalize(string input)
        {
            if (input == null) return "";

            string result = input.Trim();

            while (result.Contains("  "))
            {
                result = result.Replace("  ", " ");
            }

            return result;
        }

        // Перевіряє текст за змістом: літери, пробіли, дефіс, апостроф (і крапка для ініціалів),
        // щонайменше дві літери
        static bool LooksLikeName(string value, bool allowDot)
        {
            int letters = 0;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];

                if (char.IsLetter(c))
                {
                    letters++;
                }
                else if (c != ' ' && c != '-' && c != '\'' && c != '’' && !(allowDot && c == '.'))
                {
                    return false;
                }
            }

            return letters >= 2;
        }

        // Питає текст, доки він не пройде перевірку за змістом
        static string ReadName(string prompt, int maxLength, bool allowDot)
        {
            while (true)
            {
                string text = ReadText(prompt, maxLength);

                if (LooksLikeName(text, allowDot))
                {
                    return text;
                }

                string allowed = allowDot ? "літери, пробіли, дефіс, апостроф і крапка"
                                          : "літери, пробіли, дефіс і апостроф";
                Console.WriteLine($"Помилка: допустимі лише {allowed}, щонайменше дві літери.");
            }
        }

        // Те саме для зміни запису: порожній Enter лишає поточне значення
        static string ReadNameKeep(string prompt, string current, int maxLength, bool allowDot)
        {
            while (true)
            {
                string text = ReadTextKeep(prompt, current, maxLength);

                if (text == current || LooksLikeName(text, allowDot))
                {
                    return text;
                }

                string allowed = allowDot ? "літери, пробіли, дефіс, апостроф і крапка"
                                          : "літери, пробіли, дефіс і апостроф";
                Console.WriteLine($"Помилка: допустимі лише {allowed}, щонайменше дві літери.");
            }
        }

        // Додає книгу: спершу збирає поля в змінні, потім пише їх у масиви
        static void AddBook(int[] ids, string[] titles, string[] authors, int[] years,
                           int[] genreCodes, int[] copies, bool[] issued,
                           ref int count, ref int nextId, int capacity)
        {
            if (DenyIfNotAdmin()) return;

            if (count == capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            if (CountActiveGenres() == 0)
            {
                Console.WriteLine("У довіднику немає активних жанрів. Спершу додайте жанр (пункт 11).");
                return;
            }

            string title = ReadText("Назва", 60);
            string author = ReadName("Автор", 20, true);
            int year = ReadInt("Рік видання", 1450, DateTime.Now.Year);
            int genre = ReadGenre();
            int amount = ReadInt("Кількість примірників", 1, 100);
            bool isIssued = ReadYesNo("Чи видана зараз");

            ids[count] = nextId;
            titles[count] = title;
            authors[count] = author;
            years[count] = year;
            genreCodes[count] = genre;
            copies[count] = amount;
            issued[count] = isIssued;

            count++;
            nextId++;

            hasUnsavedChanges = true;
            Console.WriteLine($"Додано книгу №{ids[count - 1]}.");
        }

        // Обрізає довге значення з «…», коротке доповнює пробілами до потрібної ширини
        static string Fit(string value, int width)
        {
            if (value.Length <= width) return value.PadRight(width);

            return value.Substring(0, width - 1) + "…";
        }

        // Шапка таблиці книг; extra додає хвіст (наприклад, стовпець «Збіг у»)
        static void PrintBookHeader(string extra = "")
        {
            Console.WriteLine($"{"№",4} {"Назва",-32}{"Автор",-22}{"Рік",6} {"Жанр",-20}{"Прим.",7}{"Видана",9}{extra}");
            Console.WriteLine(new string('-', 102 + extra.Length));
        }

        // Текст одного рядка таблиці: назва жанру замість коду, довгі значення обрізаються
        static string BookRowText(int[] ids, string[] titles, string[] authors, int[] years,
                                 int[] genreCodes, int[] copies, bool[] issued, int i)
        {
            string mark = issued[i] ? "так" : "ні";
            return $"{ids[i],4} {Fit(titles[i], 31)} {Fit(authors[i], 21)} {years[i],6} {Fit(GenreName(genreCodes[i]), 20)}{copies[i],7}{mark,9}";
        }

        // Виводить один рядок таблиці
        static void PrintBookRow(int[] ids, string[] titles, string[] authors, int[] years,
                                int[] genreCodes, int[] copies, bool[] issued, int i)
        {
            Console.WriteLine(BookRowText(ids, titles, authors, years, genreCodes, copies, issued, i));
        }

        // Виводить усі книги таблицею (перші count комірок)
        static void PrintBooks(int[] ids, string[] titles, string[] authors, int[] years,
                              int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            PrintBookHeader();

            for (int i = 0; i < count; i++)
            {
                PrintBookRow(ids, titles, authors, years, genreCodes, copies, issued, i);
            }

            Console.WriteLine($"\nЗаписів: {count}.");
            Console.WriteLine($"Виданих зараз: {CountIssued(issued, count)}.");
        }

        // Додає в кінець сховища кілька готових книг для перевірки
        static void FillDemoBooks(int[] ids, string[] titles, string[] authors, int[] years,
                                 int[] genreCodes, int[] copies, bool[] issued,
                                 ref int count, ref int nextId, int capacity)
        {
            string[] demoTitles = { "Тигролови", "Місто", "Лісова пісня", "Тіні забутих предків",
                                    "Захар Беркут", "Кобзар", "Маруся Чурай", "Собор", "Інтернат" };
            string[] demoAuthors = { "Багряний І.", "Підмогильний В.", "Українка Л.", "Коцюбинський М.",
                                     "Франко І.", "Шевченко Т.", "Костенко Л.", "Гончар О.", "Жадан С." };
            int[] demoYears = { 1944, 1928, 1911, 1911, 1883, 1840, 1979, 1968, 2017 };
            int[] demoGenres = { 1, 2, 3, 2, 1, 4, 4, 2, 2 };
            int[] demoCopies = { 3, 2, 5, 4, 2, 6, 3, 4, 5 };
            bool[] demoIssued = { true, false, true, false, true, false, false, true, false };

            if (count + demoTitles.Length > capacity)
            {
                Console.WriteLine("Не вистачає місця для готових записів.");
                return;
            }

            for (int i = 0; i < demoTitles.Length; i++)
            {
                ids[count] = nextId;
                titles[count] = demoTitles[i];
                authors[count] = demoAuthors[i];
                years[count] = demoYears[i];
                genreCodes[count] = demoGenres[i];
                copies[count] = demoCopies[i];
                issued[count] = demoIssued[i];

                count++;
                nextId++;
            }

            Console.WriteLine($"Додано готових записів: {demoTitles.Length}. Записів у списку: {count}.");
        }

        // Рахує, скільки книг зараз видано. Нічого не виводить, а повертає число.
        // Якщо сховище порожнє (count = 0), цикл не виконується і результат 0.
        static int CountIssued(bool[] issued, int count)
        {
            int total = 0;

            for (int i = 0; i < count; i++)
            {
                if (issued[i])
                {
                    total++;
                }
            }

            return total;
        }

        // Підменю пошуку: питає вид пошуку й викликає потрібний метод
        static void SearchMenu(int[] ids, string[] titles, string[] authors, int[] years,
                              int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            Console.WriteLine("=== Пошук ===");
            Console.WriteLine("1 — за частиною назви");
            Console.WriteLine("2 — за діапазоном року видання");
            Console.WriteLine("3 — по всіх текстових полях");
            Console.WriteLine("0 — назад");
            int choice = ReadInt("Ваш вибір", 0, 3);
            Console.WriteLine();

            switch (choice)
            {
                case 1:
                    SearchByTitle(ids, titles, authors, years, genreCodes, copies, issued, count);
                    break;
                case 2:
                    SearchByYearRange(ids, titles, authors, years, genreCodes, copies, issued, count);
                    break;
                case 3:
                    SearchAnyField(ids, titles, authors, years, genreCodes, copies, issued, count);
                    break;
            }
        }

        // Шукає книги за частиною назви без урахування регістру
        static void SearchByTitle(int[] ids, string[] titles, string[] authors, int[] years,
                                 int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            string query = ReadText("Частина назви", 30);
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                // IndexOf повертає позицію збігу або -1, якщо його немає
                if (titles[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (found == 0)
                    {
                        Console.WriteLine();
                        PrintBookHeader();
                    }

                    PrintBookRow(ids, titles, authors, years, genreCodes, copies, issued, i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        // Шукає книги за діапазоном років; нижня межа не має бути більшою за верхню
        static void SearchByYearRange(int[] ids, string[] titles, string[] authors, int[] years,
                                     int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int yearFrom = ReadInt("Рік від", 1450, DateTime.Now.Year);
            int yearTo = ReadInt("Рік до", 1450, DateTime.Now.Year);

            if (yearFrom > yearTo)
            {
                Console.WriteLine("Помилка: нижня межа більша за верхню.");
                return;
            }

            int found = 0;

            for (int i = 0; i < count; i++)
            {
                if (years[i] >= yearFrom && years[i] <= yearTo)
                {
                    if (found == 0)
                    {
                        Console.WriteLine();
                        PrintBookHeader();
                    }

                    PrintBookRow(ids, titles, authors, years, genreCodes, copies, issued, i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine($"У діапазоні {yearFrom}–{yearTo} нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        // Чи збігається значення із запитом без урахування регістру.
        // mode 1 — будь-де в рядку, mode 2 — лише з початку значення
        static bool Matches(string value, string query, int mode)
        {
            if (mode == 1)
            {
                return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
        }

        // Додає назву поля до переліку через кому
        static string AddField(string list, string field)
        {
            if (list.Length == 0) return field;

            return list + ", " + field;
        }

        // Шукає один запит у назві, авторі й жанрі та показує, де був збіг
        static void SearchAnyField(int[] ids, string[] titles, string[] authors, int[] years,
                                  int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            string query = ReadText("Запит", 30);
            int mode = ReadInt("Режим (1 — будь-де в рядку, 2 — з початку значення)", 1, 2);
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                string where = "";

                if (Matches(titles[i], query, mode))
                {
                    where = AddField(where, "назва");
                }
                if (Matches(authors[i], query, mode))
                {
                    where = AddField(where, "автор");
                }
                if (Matches(GenreName(genreCodes[i]), query, mode))
                {
                    where = AddField(where, "жанр");
                }

                if (where.Length > 0)
                {
                    if (found == 0)
                    {
                        Console.WriteLine();
                        PrintBookHeader("  Збіг у");
                    }

                    Console.WriteLine(BookRowText(ids, titles, authors, years, genreCodes, copies, issued, i) + "  " + where);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        // Шукає книгу за інвентарним номером. Повертає індекс або -1, якщо такої немає.
        static int FindIndexById(int[] ids, int count, int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }

        // Питає текст; порожній Enter лишає поточне значення
        static string ReadTextKeep(string prompt, string current, int maxLength)
        {
            while (true)
            {
                Console.Write($"{prompt} [{current}]: ");
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                {
                    return current;
                }
                if (text.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: не більше {maxLength} символів.");
                    continue;
                }
                return text;
            }
        }

        // Питає ціле число в межах [min; max]; порожній Enter лишає поточне значення
        static int ReadIntKeep(string prompt, int current, int min, int max)
        {
            while (true)
            {
                Console.Write($"{prompt} [{current}]: ");
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0)
                {
                    return current;
                }
                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }

        // Питає «так» або «ні»; порожній Enter лишає поточне значення
        static bool ReadYesNoKeep(string prompt, bool current)
        {
            string shown = current ? "так" : "ні";

            while (true)
            {
                Console.Write($"{prompt} (так/ні) [{shown}]: ");
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text.Length == 0)
                {
                    return current;
                }
                if (text == "так") return true;
                if (text == "ні") return false;
                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // Змінює книгу за номером. У підказках показано поточні значення,
        // порожній Enter лишає поле без змін, інвентарний номер не редагується.
        // Нові значення спершу збираються в змінні й лише потім пишуться в масиви.
        static void EditBook(int[] ids, string[] titles, string[] authors, int[] years,
                            int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (DenyIfNotAdmin()) return;

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер книги", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Книги №{id} немає.");
                return;
            }

            Console.WriteLine($"Зміна книги №{id}. Порожній Enter лишає поле без змін.");

            string title = ReadTextKeep("Назва", titles[index], 60);
            string author = ReadNameKeep("Автор", authors[index], 20, true);
            int year = ReadIntKeep("Рік видання", years[index], 1450, DateTime.Now.Year);
            int genre = ReadGenreKeep(genreCodes[index]);
            int amount = ReadIntKeep("Кількість примірників", copies[index], 1, 100);
            bool isIssued = ReadYesNoKeep("Чи видана зараз", issued[index]);

            titles[index] = title;
            authors[index] = author;
            years[index] = year;
            genreCodes[index] = genre;
            copies[index] = amount;
            issued[index] = isIssued;

            hasUnsavedChanges = true;
            Console.WriteLine($"Книгу №{id} змінено.");
        }

        // Видаляє книгу за номером. Усе, що стоїть після видаленої, зсувається на одну
        // позицію вліво в усіх сімох масивах в одному циклі. 
        static void DeleteBook(int[] ids, string[] titles, string[] authors, int[] years,
                              int[] genreCodes, int[] copies, bool[] issued, ref int count)
        {
            if (DenyIfNotAdmin()) return;

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер книги", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Книги №{id} немає.");
                return;
            }

            if (!ReadYesNo($"Видалити книгу №{id} ({titles[index]})"))
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // До count - 1, бо на кожному кроці береться i + 1
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                titles[i] = titles[i + 1];
                authors[i] = authors[i + 1];
                years[i] = years[i + 1];
                genreCodes[i] = genreCodes[i + 1];
                copies[i] = copies[i + 1];
                issued[i] = issued[i + 1];
            }

            count--;

            hasUnsavedChanges = true;
            Console.WriteLine($"Книгу №{id} видалено. Лишилося записів: {count}.");
        }
        // Один прохід по масивах: рахує всі підсумки й віддає їх через out.
        // Для порожнього сховища повертає false, щоб не ділити на нуль.
        static bool CalcSummary(int[] ids, int[] copies, bool[] issued, int count,
                               out int total, out int issuedCount,
                               out int maxCopies, out int maxId,
                               out int minCopies, out int minId, out double average)
        {
            total = count;
            issuedCount = 0;
            maxCopies = 0;
            maxId = 0;
            minCopies = 0;
            minId = 0;
            average = 0;

            if (count == 0)
            {
                return false;
            }

            // Максимум і мінімум беремо з першого запису, а не з нуля
            maxCopies = copies[0];
            maxId = ids[0];
            minCopies = copies[0];
            minId = ids[0];
            int sum = 0;

            for (int i = 0; i < count; i++)
            {
                sum += copies[i];

                if (issued[i])
                {
                    issuedCount++;
                }
                if (copies[i] > maxCopies)
                {
                    maxCopies = copies[i];
                    maxId = ids[i];
                }
                if (copies[i] < minCopies)
                {
                    minCopies = copies[i];
                    minId = ids[i];
                }
            }

            average = (double)sum / count;
            return true;
        }

        // Виводить підсумки. Рахує CalcSummary, виводом займається цей метод.
        static void ShowSummary(int[] ids, int[] copies, bool[] issued, int count)
        {
            if (!CalcSummary(ids, copies, issued, count,
                             out int total, out int issuedCount,
                             out int maxCopies, out int maxId,
                             out int minCopies, out int minId, out double average))
            {
                Console.WriteLine("Сховище порожнє, підсумків немає.");
                return;
            }

            Console.WriteLine("=== Зведена таблиця ===");
            Console.WriteLine($"Записів: {total}.");
            Console.WriteLine($"Виданих зараз: {issuedCount}.");
            Console.WriteLine($"Найбільше примірників: {maxCopies} (книга №{maxId}).");
            Console.WriteLine($"Найменше примірників: {minCopies} (книга №{minId}).");
            Console.WriteLine($"Середня кількість примірників: {average:F2}.");
        }

        // Підменю довідника жанрів
        static void GenreMenu()
        {
            Console.WriteLine("=== Довідник жанрів ===");
            Console.WriteLine("1 — показати всі жанри");
            Console.WriteLine("2 — додати жанр");
            Console.WriteLine("3 — вимкнути або увімкнути жанр");
            Console.WriteLine("0 — назад");
            int choice = ReadInt("Ваш вибір", 0, 3);
            Console.WriteLine();

            switch (choice)
            {
                case 1:
                    ListGenres();
                    break;
                case 2:
                    AddGenre();
                    break;
                case 3:
                    ToggleGenre();
                    break;
            }
        }

        // Виводить усі позиції довідника з позначкою активності
        static void ListGenres()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            Console.WriteLine($"{"Код",4} {"Назва",-22}{"Активний",9}");
            Console.WriteLine(new string('-', 36));

            for (int i = 0; i < catCount; i++)
            {
                string mark = catActive[i] ? "так" : "ні";
                Console.WriteLine($"{catIds[i],4} {catNames[i],-22}{mark,9}");
            }

            Console.WriteLine($"\nПозицій: {catCount}.");
        }

        // Додає жанр у довідник. Назва має бути унікальною без урахування регістру.
        static void AddGenre()
        {
            if (DenyIfNotAdmin()) return;

            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }

            string name = ReadName("Назва жанру", 20, false);

            for (int i = 0; i < catCount; i++)
            {
                if (catNames[i].ToLower() == name.ToLower())
                {
                    Console.WriteLine("Такий жанр уже є.");
                    return;
                }
            }

            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;
            nextCatId++;

            hasUnsavedChanges = true;
            Console.WriteLine($"Додано жанр №{catIds[catCount - 1]}: {name}.");
        }

        // Додає готові жанри для перевірки; працює лише на порожньому довіднику
        static void FillDemoGenres()
        {
            if (catCount > 0)
            {
                Console.WriteLine("Довідник уже заповнений, готові жанри не додано.");
                return;
            }

            string[] demoNames = { "Пригодницька проза", "Психологічна проза", "Драма",
                                   "Поезія", "Фантастика", "Наукова література" };

            for (int i = 0; i < demoNames.Length; i++)
            {
                catIds[catCount] = nextCatId;
                catNames[catCount] = demoNames[i];
                catActive[catCount] = true;
                catCount++;
                nextCatId++;
            }

            Console.WriteLine($"Додано готових жанрів: {demoNames.Length}.");
        }

        // Шукає жанр за кодом. Повертає позицію в довіднику або -1, якщо такого немає.
        static int GenreIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }

        // Перекладає код жанру в назву. Для невідомого коду повертає "(невідома)"
        // замість падіння, бо код у книзі міг лишитися без жанру.
        static string GenreName(int id)
        {
            int index = GenreIndex(id);

            if (index == -1)
            {
                return "(невідома)";
            }

            return catNames[index];
        }

        // Вимикає активний жанр або вмикає вимкнений. Жанр не видаляється,
        // щоб старі книги не втратили назву.
        static void ToggleGenre()
        {
            if (DenyIfNotAdmin()) return;

            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            int id = ReadInt("Код жанру", 1, int.MaxValue);
            int index = GenreIndex(id);

            if (index == -1)
            {
                Console.WriteLine($"Жанру №{id} немає.");
                return;
            }

            if (catActive[index])
            {
                if (!ReadYesNo($"Вимкнути жанр «{catNames[index]}»"))
                {
                    Console.WriteLine("Скасовано.");
                    return;
                }

                catActive[index] = false;
                hasUnsavedChanges = true;
                Console.WriteLine($"Жанр «{catNames[index]}» вимкнено. Нові книги його не отримають.");
            }
            else
            {
                catActive[index] = true;
                hasUnsavedChanges = true;
                Console.WriteLine($"Жанр «{catNames[index]}» знову активний.");
            }
        }

        // Скільки жанрів зараз активні
        static int CountActiveGenres()
        {
            int total = 0;

            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    total++;
                }
            }

            return total;
        }

        // Перелік активних жанрів: код і назва
        static void ShowActiveGenres()
        {
            Console.WriteLine("Доступні жанри:");

            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    Console.WriteLine($"  {catIds[i]} — {catNames[i]}");
                }
            }
        }

        // Питає код, доки не отримає існуючий активний жанр
        static int ReadGenre()
        {
            ShowActiveGenres();

            while (true)
            {
                int code = ReadInt("Код жанру", 1, int.MaxValue);
                int index = GenreIndex(code);

                if (index == -1 || !catActive[index])
                {
                    Console.WriteLine("Помилка: такого активного жанру немає.");
                    continue;
                }

                return code;
            }
        }

        // Те саме для зміни: порожній Enter лишає поточний жанр
        static int ReadGenreKeep(int current)
        {
            ShowActiveGenres();

            while (true)
            {
                Console.Write($"Жанр [{GenreName(current)}]: ");
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0)
                {
                    return current;
                }
                if (!int.TryParse(text, out int code))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }

                int index = GenreIndex(code);

                if (index == -1 || !catActive[index])
                {
                    Console.WriteLine("Помилка: такого активного жанру немає.");
                    continue;
                }

                return code;
            }
        }

        // Підменю пункту 6: зведена таблиця або підсумки
        static void SummaryMenu(int[] ids, int[] years, int[] genreCodes,
                               int[] copies, bool[] issued, int count)
        {
            Console.WriteLine("=== Зведення ===");
            Console.WriteLine("1 — таблиця за жанрами й періодами видання");
            Console.WriteLine("2 — підсумки по книгах");
            Console.WriteLine("0 — назад");
            int choice = ReadInt("Ваш вибір", 0, 2);
            Console.WriteLine();

            switch (choice)
            {
                case 1:
                    ShowGrid(years, genreCodes, copies, count);
                    break;
                case 2:
                    ShowSummary(ids, copies, issued, count);
                    break;
            }
        }

        // Номер стовпця за роком видання (0–3)
        static int PeriodIndex(int year)
        {
            if (year < 1900) return 0;
            if (year < 1950) return 1;
            if (year < 2000) return 2;
            return 3;
        }

        // Рахує сітку: рядки — жанри, стовпці — періоди.
        // mode 1 — кількість книг, mode 2 — сума примірників
        static int[,] BuildGrid(int[] years, int[] genreCodes, int[] copies, int count, int mode)
        {
            int[,] grid = new int[catCount, PeriodCount];

            for (int k = 0; k < count; k++)
            {
                int row = GenreIndex(genreCodes[k]);
                int col = PeriodIndex(years[k]);

                if (row >= 0)
                {
                    if (mode == 1)
                    {
                        grid[row, col]++;
                    }
                    else
                    {
                        grid[row, col] += copies[k];
                    }
                }
            }

            return grid;
        }

        // Виводить сітку з підсумками по краях і перевіркою сум
        static void PrintGrid(int[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            int[] colTotals = new int[cols];
            int grandTotal = 0;

            Console.Write($"{"Жанр",-22}");
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{periodNames[j],11}");
            }
            Console.WriteLine($"{"Разом",11}");
            Console.WriteLine(new string('-', 22 + (cols + 1) * 11));

            for (int i = 0; i < rows; i++)
            {
                int rowTotal = 0; // свій для кожного рядка

                Console.Write($"{catNames[i],-22}");
                for (int j = 0; j < cols; j++)
                {
                    Console.Write($"{grid[i, j],11}");
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                }
                Console.WriteLine($"{rowTotal,11}");
                grandTotal += rowTotal;
            }

            Console.Write($"{"Разом",-22}");
            int sumCols = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{colTotals[j],11}");
                sumCols += colTotals[j];
            }
            Console.WriteLine($"{grandTotal,11}");

            string verdict = grandTotal == sumCols ? "збіглися" : "НЕ збіглися";
            Console.WriteLine($"\nПеревірка: сума по рядках {grandTotal}, сума по стовпцях {sumCols} — {verdict}.");
        }

        // Питає режим, будує й виводить зведену таблицю
        static void ShowGrid(int[] years, int[] genreCodes, int[] copies, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів немає, зведену таблицю не побудовано.");
                return;
            }
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній, зведену таблицю не побудовано.");
                return;
            }

            int mode = ReadInt("Режим (1 — кількість книг, 2 — сума примірників)", 1, 2);
            int[,] grid = BuildGrid(years, genreCodes, copies, count, mode);

            Console.WriteLine();
            if (mode == 1)
            {
                Console.WriteLine("Кількість книг за жанрами й періодами видання:");
            }
            else
            {
                Console.WriteLine("Сума примірників за жанрами й періодами видання:");
            }
            Console.WriteLine();
            PrintGrid(grid);
        }

        // Рахує число-відбиток пароля. Сам пароль ніде не зберігається.
        static int PasswordHash(string password)
        {
            int hash = 7;

            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }

            return hash;
        }

        // Якщо сховище користувачів порожнє, створює першого адміністратора
        static void EnsureFirstAdmin()
        {
            if (userCount > 0) return;

            userIds[userCount] = nextUserId;
            logins[userCount] = "admin";
            hashes[userCount] = PasswordHash("admin123");
            fullNames[userCount] = "Адміністратор системи";
            roles[userCount] = "адміністратор";
            userActive[userCount] = true;

            userCount++;
            nextUserId++;

            Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin123.");
        }

        // Для кожного символу рядка виводить його код і розмір у байтах (UTF-8)
        static void CharStats(string text)
        {
            Console.WriteLine($"{"Символ",8}{"Код",8}{"Байтів",9}");
            Console.WriteLine(new string('-', 25));

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int code = (int)c;
                int bytes = Encoding.UTF8.GetByteCount(c.ToString());
                Console.WriteLine($"{c,8}{code,8}{bytes,9}");
            }

            Console.WriteLine();
            Console.WriteLine($"Символів: {text.Length}.");
            Console.WriteLine($"Байтів у UTF-8: {Encoding.UTF8.GetByteCount(text)}.");
        }

        // Пункт меню: питає рядок і виводить дослід
        static void RunCharStats()
        {
            string text = ReadText("Текст для дослідження", 60);
            Console.WriteLine();
            CharStats(text);
        }

        // Приховує введені символи зірочками, Backspace стирає останню
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }

                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Реєструє нового користувача; роль завжди "користувач"
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string login = ReadText("Логін", 3, 20);

            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower())
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }

            string password = ReadPassword("Пароль: ");

            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }

            string fullName = ReadText("Прізвище та ім'я", 2, 40);

            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = PasswordHash(password);
            fullNames[userCount] = fullName;
            roles[userCount] = "користувач";
            userActive[userCount] = true;

            userCount++;
            nextUserId++;

            hasUnsavedChanges = true;
            Console.WriteLine($"Користувача {login} створено.");
            return true;
        }

        // Повертає індекс користувача, що увійшов, або -1
        static int Login()
        {
            string login = ReadText("Логін", 1, 20);
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower() && hashes[i] == hash && userActive[i])
                {
                    Console.WriteLine($"Вхід виконано. Вітаємо, {fullNames[i]}!");
                    return i;
                }
            }

            // Одне повідомлення на обидві помилки, щоб не видавати, які логіни існують
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Екран входу: доки не увійдуть, у головне меню не потрапити
        static int ShowLoginScreen()
        {
            while (true)
            {
                Console.WriteLine("=== Бібліотека: вхід ===");
                Console.WriteLine("1 — увійти");
                Console.WriteLine("2 — зареєструватися");
                Console.WriteLine("0 — вийти");
                int choice = ReadInt("Ваш вибір", 0, 2);
                Console.WriteLine();

                if (choice == 0)
                {
                    return -1;
                }
                if (choice == 2)
                {
                    Register();
                    Pause();
                    continue;
                }

                int index = Login();
                if (index != -1)
                {
                    return index;
                }
                Pause();
            }
        }

        // Чи має той, хто увійшов, права адміністратора
        static bool IsAdmin()
        {
            return roles[currentUser] == "адміністратор";
        }

        // Перевіряє права адміністратора перед дією. Повертає true, якщо прав нема
        // (тоді дію виконувати не можна), і сама виводить повідомлення.
        static bool DenyIfNotAdmin()
        {
            if (IsAdmin())
            {
                return false;
            }

            Console.WriteLine("Ця дія доступна лише адміністратору.");
            return true;
        }

        // Змінює пароль того, хто увійшов: перевіряє поточний, двічі питає новий
        static void ChangePassword()
        {
            string current = ReadPassword("Поточний пароль: ");

            if (PasswordHash(current) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль уведено неправильно.");
                return;
            }

            string newPassword = ReadPassword("Новий пароль: ");

            if (newPassword.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return;
            }

            string repeat = ReadPassword("Повторіть новий пароль: ");

            if (newPassword != repeat)
            {
                Console.WriteLine("Паролі не збіглися.");
                return;
            }

            hashes[currentUser] = PasswordHash(newPassword);
            hasUnsavedChanges = true;
            Console.WriteLine("Пароль змінено.");
        }

        // Складає повний шлях до файлу в робочій папці програми
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        // Огортає значення в лапки, якщо в ньому є роздільник, лапки або перенесення рядка.
        // Подвоює внутрішні лапки, і лише потім огортає — у зворотному порядку результат зіпсується.
        static string Escape(string value)
        {
            if (value == null) return "";

            bool needQuotes = value.Contains(Separator)
                           || value.Contains(",")
                           || value.Contains("\"")
                           || value.Contains("\n");

            if (!needQuotes) return value;

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // Записує один рядок книги: поля розділені крапкою з комою
        static string BookToLine(int[] ids, string[] titles, string[] authors, int[] years,
                                int[] genreCodes, int[] copies, bool[] issued, int i)
        {
            return ids[i] + ";" + titles[i] + ";" + authors[i] + ";" + years[i] + ";"
                 + genreCodes[i] + ";" + copies[i] + ";" + issued[i];
        }

        // Зберігає всі книги у файл books.txt, один рядок на книгу
        static void SaveBooks(int[] ids, string[] titles, string[] authors, int[] years,
                             int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (DenyIfNotAdmin()) return;

            string path = PathTo("books.txt");
            string[] lines = new string[count];

            for (int i = 0; i < count; i++)
            {
                lines[i] = BookToLine(ids, titles, authors, years, genreCodes, copies, issued, i);
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено книг: {count}. Файл: {path}");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти: {e.Message}");
            }
        }

        // Завантажує книги з books.txt. Якщо файлу немає, лишає сховище порожнім.
        static void LoadBooks(int[] ids, string[] titles, string[] authors, int[] years,
                             int[] genreCodes, int[] copies, bool[] issued,
                             ref int count, ref int nextId, int capacity)
        {
            string path = PathTo("books.txt");

            if (!File.Exists(path))
            {
                Console.WriteLine("Файл книг не знайдено, починаємо з порожнього сховища.");
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            count = 0;
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (count == capacity) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 7) continue; // битий рядок — пропускаємо

                if (!int.TryParse(parts[0], out int id)) continue;
                if (!int.TryParse(parts[3], out int year)) continue;
                if (!int.TryParse(parts[4], out int genre)) continue;
                if (!int.TryParse(parts[5], out int copyCount)) continue;
                if (!bool.TryParse(parts[6], out bool isIssued)) continue;

                ids[count] = id;
                titles[count] = parts[1];
                authors[count] = parts[2];
                years[count] = year;
                genreCodes[count] = genre;
                copies[count] = copyCount;
                issued[count] = isIssued;

                if (id > maxId) maxId = id;
                count++;
            }

            nextId = maxId + 1;
            Console.WriteLine($"Завантажено книг: {count}.");
        }

        // Зберігає довідник жанрів у файл genres.txt
        static void SaveGenres()
        {
            string path = PathTo("genres.txt");
            string[] lines = new string[catCount];

            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + catNames[i] + ";" + catActive[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено жанрів: {catCount}.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти жанри: {e.Message}");
            }
        }

        // Завантажує довідник жанрів із genres.txt
        static void LoadGenres()
        {
            string path = PathTo("genres.txt");

            if (!File.Exists(path))
            {
                Console.WriteLine("Файл жанрів не знайдено, довідник порожній.");
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            catCount = 0;
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (catCount == CatCapacity) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 3) continue;

                if (!int.TryParse(parts[0], out int id)) continue;
                if (!bool.TryParse(parts[2], out bool active)) continue;

                catIds[catCount] = id;
                catNames[catCount] = parts[1];
                catActive[catCount] = active;

                if (id > maxId) maxId = id;
                catCount++;
            }

            nextCatId = maxId + 1;
            Console.WriteLine($"Завантажено жанрів: {catCount}.");
        }

        // Зберігає користувачів у файл users.txt. Пароль не зберігається —
        // тільки його числовий відбиток.
        static void SaveUsers()
        {
            string path = PathTo("users.txt");
            string[] lines = new string[userCount];

            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i] + ";"
                         + fullNames[i] + ";" + roles[i] + ";" + userActive[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено користувачів: {userCount}.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти користувачів: {e.Message}");
            }
        }

        // Завантажує користувачів із users.txt
        static void LoadUsers()
        {
            string path = PathTo("users.txt");

            if (!File.Exists(path))
            {
                Console.WriteLine("Файл користувачів не знайдено.");
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            userCount = 0;
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (userCount == UserCapacity) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 6) continue;

                if (!int.TryParse(parts[0], out int id)) continue;
                if (!int.TryParse(parts[2], out int hash)) continue;
                if (!bool.TryParse(parts[5], out bool active)) continue;

                userIds[userCount] = id;
                logins[userCount] = parts[1];
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3];
                roles[userCount] = parts[4];
                userActive[userCount] = active;

                if (id > maxId) maxId = id;
                userCount++;
            }

            nextUserId = maxId + 1;
            Console.WriteLine($"Завантажено користувачів: {userCount}.");
        }

        // Зберігає всі три сутності одним пунктом меню
        static void SaveAll(int[] ids, string[] titles, string[] authors, int[] years,
                           int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (DenyIfNotAdmin()) return;

            SaveGenres();
            SaveBooks(ids, titles, authors, years, genreCodes, copies, issued, count);
            SaveUsers();
            hasUnsavedChanges = false;
        }

        // Завантажує всі три сутності в правильному порядку:
        // спершу довідник, потім книги (бо книги посилаються на жанри), потім користувачі
        static void LoadAll(int[] ids, string[] titles, string[] authors, int[] years,
                           int[] genreCodes, int[] copies, bool[] issued,
                           ref int count, ref int nextId, int capacity)
        {
            LoadGenres();
            LoadBooks(ids, titles, authors, years, genreCodes, copies, issued,
                      ref count, ref nextId, capacity);
            LoadUsers();
        }

        // Вивантажує книги в CSV: заголовок, явний формат дати тут не потрібен
        // (у книги немає дати), дробових чисел теж немає — усі поля цілі або текстові.
        static void ExportCsv(int[] ids, string[] titles, string[] authors, int[] years,
                             int[] genreCodes, int[] copies, bool[] issued, int count)
        {
            if (DenyIfNotAdmin()) return;

            string path = PathTo("books.csv");
            string[] lines = new string[count + 1];

            lines[0] = string.Join(Separator,
                "Номер", "Назва", "Автор", "Рік", "Жанр", "Примірники", "Видана");

            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(Separator,
                    ids[i].ToString(),
                    Escape(titles[i]),
                    Escape(authors[i]),
                    years[i].ToString(),
                    genreCodes[i].ToString(),
                    copies[i].ToString(),
                    issued[i].ToString());
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папку для збереження не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав для запису у файл або папку.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
            }
        }

        // Розбирає один рядок CSV книги. Повертає порожній рядок, якщо запис коректний,
        // інакше — причину відхилення.
        static string ParseCsvBookLine(string line, out int id, out string title, out string author,
                                      out int year, out int genre, out int copyCount, out bool isIssued)
        {
            id = 0; title = ""; author = ""; year = 0; genre = 0; copyCount = 0; isIssued = false;

            string[] parts = SplitCsvLine(line);

            if (parts.Length != 7)
            {
                return $"очікувалося 7 полів, отримано {parts.Length}";
            }
            if (!int.TryParse(parts[0], out id))
            {
                return $"«{parts[0]}» — номер не число";
            }
            if (!int.TryParse(parts[3], out year))
            {
                return $"«{parts[3]}» — рік не число";
            }
            if (!int.TryParse(parts[4], out genre))
            {
                return $"«{parts[4]}» — код жанру не число";
            }
            if (!int.TryParse(parts[5], out copyCount))
            {
                return $"«{parts[5]}» — кількість примірників не число";
            }
            if (!bool.TryParse(parts[6], out isIssued))
            {
                return $"«{parts[6]}» — ознака виданості не True/False";
            }

            title = parts[1];
            author = parts[2];
            return "";
        }

        // Розбиває рядок CSV на поля, враховуючи лапки: роздільник усередині лапок
        // не вважається межею поля, а подвоєні лапки перетворюються на одну.
        static string[] SplitCsvLine(string line)
        {
            string[] fields = new string[20];
            int count = 0;
            string current = "";
            bool inQuotes = false;
            int i = 0;

            while (i < line.Length)
            {
                char c = line[i];

                if (inQuotes)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current += '"';
                        i += 2;
                        continue;
                    }
                    if (c == '"')
                    {
                        inQuotes = false;
                        i++;
                        continue;
                    }
                    current += c;
                    i++;
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                        i++;
                        continue;
                    }
                    if (line[i] == Separator[0])
                    {
                        if (count == fields.Length) return fields;
                        fields[count] = current;
                        count++;
                        current = "";
                        i++;
                        continue;
                    }
                    current += c;
                    i++;
                }
            }

            if (count == fields.Length) return fields;
            fields[count] = current;
            count++;

            string[] result = new string[count];
            for (int k = 0; k < count; k++) result[k] = fields[k];
            return result;
        }

        // Імпортує книги з books.csv.
        // replace: true – спершу очищує сховище, false – додає до наявних записів.
        static void ImportCsv(int[] ids, string[] titles, string[] authors, int[] years,
            int[] genreCodes, int[] copies, bool[] issued,
            ref int count, ref int nextId, int capacity, bool replace)
        {
            if (DenyIfNotAdmin()) return;

            string path = PathTo("books.csv");

            try
            {
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException();
                }

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);

                // Очищуємо сховище лише після успішного читання файлу
                if (replace)
                {
                    count = 0;
                }

                int maxId = replace ? 0 : nextId - 1;
                int accepted = 0;
                int rejected = 0;
                int overflow = 0;

                // Пропускаємо перший рядок лише якщо це заголовок (перше поле не число)
                int startIndex = 0;
                if (lines.Length > 0)
                {
                    string[] firstParts = SplitCsvLine(lines[0]);
                    if (firstParts.Length == 0 || !int.TryParse(firstParts[0], out _))
                    {
                        startIndex = 1;
                    }
                }

                for (int i = startIndex; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i]))
                    {
                        continue;
                    }

                    string reason = ParseCsvBookLine(lines[i], out int id, out string title,
                        out string author, out int year, out int genre,
                        out int copyCount, out bool isIssued);

                    if (reason.Length > 0)
                    {
                        Console.WriteLine($"Рядок {i + 1}: {reason}");
                        rejected++;
                        continue;
                    }

                    if (count >= capacity)
                    {
                        overflow++;
                        continue;
                    }

                    // При додаванні видаємо новий унікальний ID, при заміні лишаємо ID з файлу
                    if (!replace)
                    {
                        maxId++;
                        id = maxId;
                    }
                    else if (id > maxId)
                    {
                        maxId = id;
                    }

                    ids[count] = id;
                    titles[count] = title;
                    authors[count] = author;
                    years[count] = year;
                    genreCodes[count] = genre;
                    copies[count] = copyCount;
                    issued[count] = isIssued;
                    count++;
                    accepted++;
                }

                nextId = maxId + 1;
                if (replace || accepted > 0) hasUnsavedChanges = true;

                Console.WriteLine();
                Console.WriteLine($"Прочитано рядків: {accepted + rejected + overflow}");
                Console.WriteLine($"Прийнято: {accepted}, відхилено: {rejected}.");
                if (overflow > 0)
                {
                    Console.WriteLine($"Не влізло в сховище: {overflow} записів.");
                }
            }
            // В ImportCsv:
            catch (FileNotFoundException)
            {
                Console.WriteLine("Файл не знайдено.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папку з файлом не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав для читання файлу.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати файл: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
            }
        }

        // Питає режим імпорту і запускає ImportCsv
        static void ImportMenu(int[] ids, string[] titles, string[] authors, int[] years,
            int[] genreCodes, int[] copies, bool[] issued,
            ref int count, ref int nextId, int capacity)
        {
            if (DenyIfNotAdmin()) return;

            Console.WriteLine("1 — додати до наявних записів");
            Console.WriteLine("2 — замінити всі записи");
            int choice = ReadInt("Режим", 1, 2);
            Console.WriteLine();

            ImportCsv(ids, titles, authors, years, genreCodes, copies, issued,
                ref count, ref nextId, capacity, choice == 2);
        }
    }
}