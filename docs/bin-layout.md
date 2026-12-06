# Папка bin/dll

DLL в корне bin — рабочие зависимости, а не временные файлы. Новая схема выводит
библиотеки и служебные файлы SDK в bin/dll, сохраняя привычные EXE в корне:

```text
bin/
  Client.exe
  Editor.exe
  Server.exe
  .zonereborn-layout
  client.json                 # существующая пользовательская конфигурация
  network-client.json
  server.json
  dll/                        # полный набор файлов выполнения .NET/native/CEF
    Client.dll, Editor.dll, Server.dll
    *.dll, *.deps.json, *.runtimeconfig.json, *.pdb
    Client.exe, Editor.exe, Server.exe  # обычные SDK-host для IDE/publish
    CefSharp.BrowserSubprocess.exe
    *.pak, icudtl.dat, v8_context_snapshot.bin
    runtimes/, locales/
  packs/
  public-data/
  server-data/
  logs/
```

Корневые EXE создаются штатной задачей SDK CreateAppHost с путём
`dll/<приложение>.dll`. Внутри dll сохранён обычный набор файлов SDK: .deps.json
не переписывается, собственный загрузчик managed-сборок не добавляется. Native
поиск Windows настраивается до вызова CefSharp; его subprocess и ресурсы остаются
рядом с библиотеками. Локально поставляемые FMOD DLL копируются из старого корня
при сборке, если там ещё присутствуют.

Данные и относительные пути конфигурации продолжают разрешаться от bin, а не dll.
Конфигурация в корне имеет приоритет. Если её нет, используется копия SDK в dll.
Marker `.zonereborn-layout` отличает этот вариант от обычного плоского publish.
При нестандартном OutputPath/OutDir дополнительные корневые launchers не создаются.
Утилиты выводятся отдельно в artifacts/tools/<проект>/.

SDK Clean пока не удаляет дополнительные корневые EXE и marker. После очистки
runtime-каталога требуется пересборка, прежде чем снова запускать эти EXE.

## Переход со старой папки

1. Закрыть приложения. Самостоятельно пересобрать Client, Editor и Server.
   Сборки не выполнялись агентом из-за AGENTS.md.
2. Посмотреть предполагаемые перемещения из корня проекта:

   ```powershell
   .\src\Tools\Deployment\Move-BinLibraries.ps1 -ProjectRoot 'Z:\ZoneReborn' -WhatIf
   ```

3. Перенести оставшиеся старые файлы:

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\Tools\Deployment\Move-BinLibraries.ps1 -ProjectRoot 'Z:\ZoneReborn'
   ```

Скрипт сначала проверяет все три корневых EXE и наличие их runtime-файлов.
Если EXE ещё ищет DLL рядом с собой, скрипт прекращает работу до перемещений.
Старые копии, для которых уже есть файлы в dll, перемещаются в
artifacts/bin-layout-backup/<дата-id>, а не перезаписывают новые версии.
Исходные папки пакетов, логов, конфигурации и старые каталоги runtimes/locales
не затрагиваются. Старый NetworkProbe архивируется как служебный инструмент.
Без пересборки действующие DLL перемещать нельзя.

Параметр ProjectRoot можно опустить: корень определяется относительно файла
скрипта после связывания параметров. Если оболочка не предоставляет путь файла,
нужно передать ProjectRoot явно, как в примерах выше.

Проверка изменения ограничена чтением SDK/исходников и статическим разбором.
Сборки, EXE, сервер, редактор, тесты и сам скрипт миграции агентом не запускались.
