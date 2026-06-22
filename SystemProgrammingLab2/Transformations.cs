using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SystemProgrammingLab2;

// В этом классе я собрала обработку данных для всех пятнадцати вариантов.
// Отделение алгоритмов от Win32-кода позволяет независимо проверить каждый вариант.
internal static partial class Transformations
{
    internal static readonly string[] Names =
    {
        "Изменить регистр содержимого файла",
        "Изменить язык содержимого файла",
        "Зеркально отобразить содержимое файла",
        "Отсортировать числа по убыванию",
        "Отсортировать числа по возрастанию",
        "Найти минимальное число",
        "Найти максимальное число",
        "Упорядочить буквы по алфавиту",
        "Упорядочить буквы в обратном алфавитном порядке",
        "Посчитать строчные и прописные буквы",
        "Посчитать русские и латинские буквы",
        "Посчитать цифры",
        "Удалить все буквы а и записать количество",
        "Заменить буквы числовыми кодами",
        "Заменить строчные русские буквы на прописные"
    };

    internal static string Apply(int variant, string text) => variant switch
    {
        // Для выбранного номера вызывается только соответствующее преобразование.
        1 => new string(text.Select(ChangeCase).ToArray()),
        2 => ChangeKeyboardLanguage(text),
        3 => new string(text.Reverse().ToArray()),
        4 => SortNumbers(text, descending: true),
        5 => SortNumbers(text, descending: false),
        6 => NumberResult(text, minimum: true),
        7 => NumberResult(text, minimum: false),
        8 => SortLetters(text, descending: false),
        9 => SortLetters(text, descending: true),
        10 => CountCase(text),
        11 => CountAlphabets(text),
        12 => $"Количество цифр: {text.Count(char.IsDigit)}",
        13 => RemoveA(text),
        14 => ReplaceLettersWithCodes(text),
        15 => new string(text.Select(c => IsLowerRussian(c) ? char.ToUpper(c, CultureInfo.GetCultureInfo("ru-RU")) : c).ToArray()),
        _ => throw new ArgumentOutOfRangeException(nameof(variant))
    };

    private static char ChangeCase(char c) =>
        char.IsUpper(c) ? char.ToLower(c) : char.IsLower(c) ? char.ToUpper(c) : c;

    private static string ChangeKeyboardLanguage(string text)
    {
        // В варианте 2 я имитирую смену раскладки: символ заменяется клавишей,
        // расположенной на том же месте русской или английской клавиатуры.
        const string english = "`qwertyuiop[]asdfghjkl;'zxcvbnm,.~QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>";
        const string russian = "ёйцукенгшщзхъфывапролджэячсмитьбюЁЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮ";
        var result = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            var index = english.IndexOf(c);
            if (index >= 0) result.Append(russian[index]);
            else
            {
                index = russian.IndexOf(c);
                result.Append(index >= 0 ? english[index] : c);
            }
        }
        return result.ToString();
    }

    private static double[] ReadNumbers(string text) => NumberRegex()
        .Matches(text)
        .Select(match => double.Parse(match.Value.Replace(',', '.'), CultureInfo.InvariantCulture))
        .ToArray();

    private static string SortNumbers(string text, bool descending)
    {
        var numbers = ReadNumbers(text);
        var ordered = descending ? numbers.OrderByDescending(x => x) : numbers.OrderBy(x => x);
        return string.Join(" ", ordered.Select(x => x.ToString(CultureInfo.InvariantCulture)));
    }

    private static string NumberResult(string text, bool minimum)
    {
        var numbers = ReadNumbers(text);
        if (numbers.Length == 0) return "В файле не найдено чисел.";
        var value = minimum ? numbers.Min() : numbers.Max();
        return $"{(minimum ? "Минимальное" : "Максимальное")} число: {value.ToString(CultureInfo.InvariantCulture)}";
    }

    private static string SortLetters(string text, bool descending)
    {
        // Сортирую только буквы, а пробелы и знаки препинания оставляю на исходных позициях.
        var culture = CultureInfo.GetCultureInfo("ru-RU");
        var letters = text.Where(char.IsLetter);
        letters = descending
            ? letters.OrderByDescending(c => c.ToString(), StringComparer.Create(culture, true))
            : letters.OrderBy(c => c.ToString(), StringComparer.Create(culture, true));
        using var iterator = letters.GetEnumerator();
        return new string(text.Select(c =>
        {
            if (!char.IsLetter(c)) return c;
            iterator.MoveNext();
            return iterator.Current;
        }).ToArray());
    }

    private static string CountCase(string text) =>
        $"Строчных букв: {text.Count(char.IsLower)}{Environment.NewLine}" +
        $"Прописных букв: {text.Count(char.IsUpper)}";

    private static string CountAlphabets(string text) =>
        $"Русских букв: {text.Count(IsRussian)}{Environment.NewLine}" +
        $"Латинских букв: {text.Count(IsLatin)}";

    private static string RemoveA(string text)
    {
        var removed = text.Count(c => c is 'а' or 'А' or 'a' or 'A');
        var result = new string(text.Where(c => c is not ('а' or 'А' or 'a' or 'A')).ToArray());
        return $"{result.TrimEnd()}{Environment.NewLine}Удалено букв а: {removed}";
    }

    private static string ReplaceLettersWithCodes(string text) => string.Join(" ",
        text.Select(c => char.IsLetter(c) ? ((int)c).ToString() : c.ToString()));

    private static bool IsRussian(char c) => c is >= 'А' and <= 'я' or 'Ё' or 'ё';
    private static bool IsLowerRussian(char c) => c is >= 'а' and <= 'я' or 'ё';
    private static bool IsLatin(char c) => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z';

    [GeneratedRegex(@"[-+]?\d+(?:[.,]\d+)?")]
    private static partial Regex NumberRegex();
}
