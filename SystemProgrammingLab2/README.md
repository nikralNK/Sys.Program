# Лабораторная работа № 2

Консольное приложение по образцу видео с сайта ТГТУ. Для работы с файлом
используются Win32 API: `CreateFile`, `GetFileSizeEx`, `CreateFileMapping`,
`MapViewOfFile`, `CopyMemory` (`Marshal.Copy`), `UnmapViewOfFile` и `CloseHandle`.

Запуск:

```powershell
dotnet run --project .\SystemProgrammingLab2\SystemProgrammingLab2.csproj
```

Можно передать путь и вариант через аргументы:

```powershell
dotnet run --project .\SystemProgrammingLab2\SystemProgrammingLab2.csproj -- file.txt 1
```
