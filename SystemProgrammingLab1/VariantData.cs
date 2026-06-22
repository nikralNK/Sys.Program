namespace SystemProgrammingLab1;

// В этих записях я храню данные одного варианта: три цвета,
// функции времени и дополнительные API-функции из таблицы задания.
internal sealed record ColorItem(string Name, int Index);

internal sealed record VariantInfo(
    ColorItem[] Colors,
    string[] TimeFunctions,
    string[] AdditionalFunctions);

internal static class VariantData
{
    // Таблицу вариантов я вынесла из формы отдельно, чтобы интерфейс не содержал большой список констант.
    private static ColorItem C(string name, int index) => new(name, index);

    internal static readonly VariantInfo[] All =
    {
        new([C("COLOR_3DDKSHADOW", 21), C("COLOR_BTNTEXT", 18), C("COLOR_ACTIVECAPTION", 2)],
            ["GetSystemTime", "GetTimeZoneInformation", "EnumCalendarInfo"],
            ["ActivateKeyboardLayout", "GetCurrencyFormat", "GetLastError", "OemToChar"]),
        new([C("COLOR_3DFACE", 15), C("COLOR_CAPTIONTEXT", 9), C("COLOR_BACKGROUND", 1)],
            ["GetLocalTime", "GetTimeZoneInformation", "EnumDateFormats"],
            ["CharToOem", "GetCursor", "GetLocaleInfo", "OemToCharBuff"]),
        new([C("COLOR_BTNFACE", 15), C("COLOR_GRAYTEXT", 17), C("COLOR_DESKTOP", 1)],
            ["GetSystemTime", "GetTimeZoneInformation", "EnumTimeFormats"],
            ["AnsiToOemBuff", "GetCursorPos", "GetNumberFormat", "SetCaretPos"]),
        new([C("COLOR_3DHILIGHT", 20), C("COLOR_HIGHLIGHT", 13), C("COLOR_ACTIVEBORDER", 10)],
            ["GetLocalTime", "GetTimeZoneInformation", "GetMessageTime"],
            ["ClipCursor", "GetDoubleClickTime", "GetOEMCP", "SetCursor"]),
        new([C("COLOR_3DHIGHLIGHT", 20), C("COLOR_HIGHLIGHTTEXT", 14), C("COLOR_WINDOWTEXT", 8)],
            ["GetSystemTime", "GetTimeZoneInformation", "GetSystemTimeAdjustment"],
            ["CreateCaret", "GetEnvironmentStrings", "GetQueueStatus", "SetCursorPos"]),
        new([C("COLOR_BTNHILIGHT", 20), C("COLOR_INACTIVEBORDER", 11), C("COLOR_WINDOW", 5)],
            ["GetLocalTime", "GetTimeZoneInformation", "GetTickCount"],
            ["DestroyCaret", "GetEnvironmentVariable", "GetSystemDefaultLangID", "SetDoubleClickTime"]),
        new([C("COLOR_BTNHIGHLIGHT", 20), C("COLOR_INACTIVECAPTION", 3), C("COLOR_SCROLLBAR", 0)],
            ["GetSystemTime", "GetTimeZoneInformation", "GetTimeFormat"],
            ["EnumSystemCodePages", "GetInputState", "GetLastError", "SetKeyboardState"]),
        new([C("COLOR_3DLIGHT", 22), C("COLOR_INACTIVECAPTIONTEXT", 19), C("COLOR_MENUTEXT", 7)],
            ["GetLocalTime", "GetTimeZoneInformation", "SetSystemTime"],
            ["ExitWindowsEx", "GetKBCodePage", "GetSystemDefaultLCID", "SetCaretBlinkTime"]),
        new([C("COLOR_3DSHADOW", 16), C("COLOR_INFOBK", 24), C("COLOR_MENU", 4)],
            ["GetSystemTime", "GetTimeZoneInformation", "SetLocalTime"],
            ["GetACP", "GetKeyboardLayout", "GetSystemPowerStatus", "SetComputerName"]),
        new([C("COLOR_BTNSHADOW", 16), C("COLOR_INFOTEXT", 23), C("COLOR_CAPTIONTEXT", 9)],
            ["GetLocalTime", "GetTimeZoneInformation", "SetSystemTimeAdjustment"],
            ["GetAsyncKeyState", "GetKeyboardLayoutList", "GetTickCount", "SetLocaleInfo"]),
        new([C("COLOR_ACTIVEBORDER", 10), C("COLOR_MENU", 4), C("COLOR_INACTIVEBORDER", 11)],
            ["GetSystemTime", "GetTimeZoneInformation", "SetTimeZoneInformation"],
            ["GetCaretBlinkTime", "GetKeyboardLayoutName", "GetLastError", "SetSystemCursor"]),
        new([C("COLOR_ACTIVECAPTION", 2), C("COLOR_MENUTEXT", 7), C("COLOR_BTNFACE", 15)],
            ["GetLocalTime", "GetTimeZoneInformation", "SystemTimeToTzSpecificLocalTime"],
            ["GetCaretPos", "GetKeyboardState", "GetUserDefaultLangID", "SetSystemPowerState"]),
        new([C("COLOR_APPWORKSPACE", 12), C("COLOR_SCROLLBAR", 0), C("COLOR_BTNTEXT", 18)],
            ["GetSystemTime", "GetTimeZoneInformation", "SetLocalTime"],
            ["GetClipCursor", "GetKeyboardType", "GetUserDefaultLCID", "ShowCursor"]),
        new([C("COLOR_BACKGROUND", 1), C("COLOR_WINDOW", 5), C("COLOR_INFOTEXT", 23)],
            ["GetLocalTime", "GetTimeZoneInformation", "SetSystemTime"],
            ["GetCommandLine", "GetKeyNameText", "MessageBeep", "SwapMouseButton"]),
        new([C("COLOR_DESKTOP", 1), C("COLOR_WINDOWTEXT", 8), C("COLOR_INFOTEXT", 23)],
            ["GetSystemTime", "GetTimeZoneInformation", "SetLocalTime"],
            ["GetCPInfo", "GetKeyState", "GetLastError", "UnloadKeyboardLayout"])
    };
}
