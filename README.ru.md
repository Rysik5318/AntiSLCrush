# AntiSLCrush

[English](README.md) | **Русский**

![SCP:SL Plugin](https://img.shields.io/badge/SCP--SL%20Plugin-blue?style=for-the-badge)
![Game version](https://img.shields.io/badge/SCP%3ASL-15.0%20beta%202-darkred?style=for-the-badge)
![Language](https://img.shields.io/badge/Language-C%23-blueviolet?style=for-the-badge)
[![Загрузки](https://img.shields.io/github/downloads/Rysik5318/AntiSLCrush/total?style=for-the-badge&color=brightgreen&label=%D0%97%D0%B0%D0%B3%D1%80%D1%83%D0%B7%D0%BA%D0%B8)](https://github.com/Rysik5318/AntiSLCrush/releases)

AntiSLCrush — плагин LabApi для серверов SCP: Secret Laboratory. Он защищает сервер от крашей, зависаний, скачков пинга и переполнения памяти, которые вызывают атаки, ошибки игры и другие плагины.

Это изменённая версия [AntiSLCrush от ui_2506](https://github.com/ui2506/AntiSLCrush), её поддерживает [Rysik5318](https://github.com/Rysik5318).

> **Если будут новые проблемы и плагин не помогает, напишите Rysik5318 в Discord!**

| Версия игры | Архив | Ветка |
|---|---|---|
| 14.2.9 | `AntiSLCrush-SCPSL-14.2.9.zip` | [main](../../tree/main) |
| 15.0 public beta 2 | `AntiSLCrush-SCPSL-15.0.zip` | [scpsl-15.0](../../tree/scpsl-15.0) |

Оба архива лежат в одном релизе. Скачивайте тот, который подходит к вашей версии игры.

## От чего защищает

**Сетевые пакеты**
- Повреждённые, вложенные друг в друга и неполные пакеты
- Пакеты от отклонённых и закрытых соединений
- Флуд запросами статуса сервера

**Сообщения от клиентов**
- Массивы, списки и байты, у которых заявленная длина больше присланных данных
- Слишком большие ключи и подписи
- Обрезанные сообщения и битые пачки сообщений
- Слишком большие команды способностей и предметов
- Обрезанные команды атак, которые сдвигают других игроков
- Слишком много пакетов, слишком много сообщений одного типа и сообщения, которые занимают слишком много времени
- Битое время в запросах на подбор предметов
- NaN и бесконечность в числах, векторах и поворотах

**Стабильность игры**
- Уничтоженные объекты, из-за которых игроки не могут зайти
- Обращения к сети из фоновых потоков (плагин пишет о них в лог)
- Спам в лог по вине клиентов

## Баны

Баны временные, выдаются по IP и хранятся только в памяти. Перезапуск сервера их снимает.

| Причина | Что происходит |
|---|---|
| Данные, которые настоящий клиент никогда не шлёт | Бан на 3 минуты (`attack_ban_seconds`) |
| Данные от неизвестного соединения | Бан на 10 секунд (`unknown_connection_ban_seconds`) |
| Больше 5000 пакетов в секунду | Бан на 3 минуты (`attack_ban_seconds`) |
| Слишком много сообщений или слишком большая команда | Отключение без бана |
| Больше 200 сообщений, которые за секунду занимают сервер больше чем на 500 мс | Отключение без бана |

Плагин не может уменьшить трафик, который доходит до сервера. Если адрес продолжает атаковать, заблокируйте его в файрволе или попросите об этом хостинг.

## Установка

1. Скачайте `AntiSLCrush-SCPSL-15.0.zip` со страницы [Releases](../../releases). В архиве обе DLL уже лежат в нужных папках.
2. **Обязательно:** положите `0Harmony.dll` (Harmony 2.4.3) в `LabAPI/dependencies/global` вместо старой версии. Плагин собран под эту версию и с более старой может не запуститься.
3. Положите `AntiSLCrush.dll` в `LabAPI/plugins/global`. Другие версии AntiSLCrush удалите.
4. Полностью перезапустите сервер.

В логе должно появиться:

```
Successfully loaded 0Harmony, Version=2.4.3.0
Successfully enabled 'AntiSLCrush', Version: 3.9.2
ReadArray/ReadList patched, methods: 7.
```

## Настройка

| Параметр | По умолчанию | Описание |
|---|---|---|
| `debug` | `true` | Писать в лог дополнительные сообщения |
| `attack_ban_seconds` | `180` | На сколько секунд банить IP за атаку. `0` отключает эти баны, но сами данные всё равно отклоняются |
| `unknown_connection_ban_seconds` | `10` | На сколько секунд банить IP за данные от неизвестного соединения. Такое бывает и у обычных игроков, поэтому не ставьте много. `0` отключает эти баны |

Новые параметры сами появятся в существующем `config.yml` при следующем запуске. После изменения настроек перезапустите сервер.

## Сообщения в логе

| Сообщение | Что значит |
|---|---|
| `Rejected malformed packet from IP=...` | Клиент прислал недопустимые данные и получил бан |
| `[Merged] Rejected ... from IP=...` | Атака повреждёнными или вложенными пакетами |
| `[Fragments] Rejected message from IP=...` | Попытка забить память сервера |
| `[MessageLimiter] Disconnecting IP=...` | Клиент превысил лимит. Если это был обычный игрок, сообщите об этом |
| `[CRITICAL THREAD VIOLATION]` | Другой плагин обращается к сети из фонового потока. Какой именно, видно по стеку вызовов |

## Поддержка

Напишите **Rysik5318** в Discord. Приложите полный лог сервера, а при скачках пинга ещё и сетевой дамп, если он есть.

Пожалуйста, не публикуйте логи с IP-адресами игроков и подробности новых атак.

## Сборка

Проект собирается под .NET Framework 4.8. Нужны .NET SDK с поддержкой C# 12 или новее и .NET Framework 4.8 targeting pack. Зависимости NuGet скачиваются сами.

В переменной окружения `SL_REFERENCES` укажите папку с DLL игры от вашей версии сервера. Пример для PowerShell:

```powershell
$env:SL_REFERENCES = "C:\path\to\game-assemblies"
dotnet build AntiSLCrush.sln -c Release
```

В этой папке должны быть `Northwood.SCPSL-Publicized.dll`, `Mirror-Publicized.dll`, `LiteNetLib4Mirror-Publicized.dll`, `UnityEngine.CoreModule-Publicized.dll`, `NorthwoodLib.dll`, `Pooling.dll` и `YamlDotNet.dll`.

Для Visual Studio добавьте `SL_REFERENCES` в переменные среды пользователя Windows и перезапустите Visual Studio.

Готовый плагин появится в `AntiSLCrush/bin/Release/AntiSLCrush.dll`.

## Авторы

- **[ui_2506](https://github.com/ui2506)** — автор оригинального AntiSLCrush
- **[Rysik5318](https://github.com/Rysik5318)** — автор этой изменённой версии
- **[sickmane0](https://github.com/sickmane0)** — помощь в поиске эксплойтов

`SecureNetThreading.cs` содержит код на основе [AntiDDoS](https://github.com/I-WAS-FUTURE/AntiDDoS) от I-WAS-FUTURE.

ui_2506 не делал изменений в этой версии и не одобрял их.

## Лицензия

[ui_2506 Non-Commercial License](LICENSE.md). Коммерческое использование запрещено, а в изменённых версиях нужно сохранять указание автора и эту лицензию.

[Harmony](https://github.com/pardeike/Harmony) от Andreas Pardeike распространяется вместе с релизами по лицензии MIT.
