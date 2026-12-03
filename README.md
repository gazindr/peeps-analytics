# Analytics

Unity-пакет: менеджер аналитики, remote config и HTML-воронка загрузки.

## Установка в Unity

1. **Window → Package Manager**
2. Кнопка **+** → **Add package from git URL**
3. Вставь:

```
https://github.com/gazindr/peeps-analytics.git
```

4. **Add**

После импорта:
- **BetterAnalytics → Game Folder** — сверху **Host**, ниже папка игры. Хост изначально пустой: впиши только домен, например `example.com`. Схему можно не писать: `funnel.js` сам ставит `https://`. Без схемы на Яндексе POST становится относительным и CDN отвечает 405. Папка игры — имя проекта на сервере (`НазваниеИгры`). Apply пишет оба значения в объекты сцены, в префабы `Analytics` / `SDK` / `RemoteConfig` и в `funnel.js`. Весь проект он не сканирует.
- **BetterAnalytics → Add Analytics object to scene**
- **BetterAnalytics → Add Remote Config object to scene** — Host и Game Folder подставятся из аналитики
- **Connect funnel.js in HTML** (в том же окне или в меню) — впишет в `index.html` шаблона первой строкой в `<head>`:

```html
<script src="./funnel.js"></script>
```

Так воронка стартует до Unity. Нужен WebGL Template проекта (`Assets/WebGLTemplates/...`, в Player Settings).

## Подключение через ИИ

В репозитории есть скилл [`Skills~/peeps-analytics-setup/SKILL.md`](Skills~/peeps-analytics-setup/SKILL.md).
По нему любая ИИ подключит всё по шагам:
- пакет;
- Host и Game Folder;
- объект Analytics;
- WebGL-шаблон с `funnel.js`;
- Remote Config;
- gameplay start (C2P);
- воронки уровней;
- проверку.

Как дать скилл своей ИИ:
- **Claude Code:** скопируй папку `peeps-analytics-setup` в `.claude/skills/` проекта или в
  `~/.claude/skills/` и попроси «подключи peeps-analytics».
- **Cursor и другие:** дай ссылку на файл
  `https://github.com/gazindr/peeps-analytics/blob/main/Skills~/peeps-analytics-setup/SKILL.md` или вставь его
  текст в чат и попроси подключить проект по нему.

Папка `Skills~` в Unity не импортируется.

## Что внутри

| Часть | Назначение |
| --- | --- |
| `AnalyticsManager` | heartbeat, playtime, FPS, кастомные события → `analytics.php`. На старте шлёт `HTML_ / gameready` |
| `AnalyticsFunnel` | `SetFunnel("Level1", 1)` → `funnel.php`. `gameready` считает время от того же старта, что и `gameloading` |
| `funnel.js` | HTML-воронка `start_loading` / `loaded` до старта Unity, пишет `game loaded` / `game ready` в консоль. С 1.9.0 — `gameplay_start` при первом gameplay start (C2P) |
| `HtmlFunnel.jslib` | общий `player_id` у HTML и C# |
| `RemoteConfigLoader` | только получает флаги |
| `RemoteConfigActions` | закрытый скрипт игры: читает лоадер и применяет флаги |

Вызовы аналитики:

```csharp
AnalyticsManager.Instance.SendCustomEvent("ShopOpen");
AnalyticsFunnel.Instance.SetFunnel("Level1", "Start");
AnalyticsFunnel.Instance.SetFunnel("Level1", 1);
```

## C2P (gameplay start)

C2P в админке — доля запусков, которые от начала загрузки (`HTML_ / start_loading`) дошли до первого gameplay start (`HTML_ / gameplay_start`, один раз за запуск).

`funnel.js` сам ловит первый вызов:

- `PokiSDK.gameplayStart()`
- `CrazyGames.SDK.game.gameplayStart()`
- Yandex `GameplayAPI.start()`
- Playgama Bridge `sendMessage('gameplay_started')` / `sendMessage('level_started')`

Код игры трогать не нужно. Если геймплей стартует без этих SDK, вызови сам:

```csharp
AnalyticsFunnel.Instance.GameplayStart(); // можно на каждом старте уровня — считается только первый
```

Обновление пакета само заменит `funnel.js` в шаблонах `Assets/WebGLTemplates/*`, если файл не правили руками (Host и Game Folder сохраняются, старый файл — в `Library/BetterAnalytics`). Изменённый вручную `funnel.js` не трогается: в консоли будет предупреждение — перенеси правки в новый шаблон (**Reinstall funnel.js**) или вызывай `GameplayStart()` из игры.

## Remote Config

Два скрипта. Не смешивай их.

1. `RemoteConfigLoader` — пакетный. Качает флаги. Игровую логику сюда не пиши. Host и Game Folder берутся из аналитики.
2. `RemoteConfigActions` — закрытый скрипт проекта (`Assets/BetterAnalytics/RemoteConfigActions.cs`). Подписывается на лоадер и интерпретирует флаги для игры.

Кнопка **Add Remote Config object to scene** добавит оба компонента и создаст `RemoteConfigActions`, если его ещё нет.

В `RemoteConfigActions`:

```csharp
void Apply()
{
    string version = RemoteConfigLoader.GetString("Version", "0.0.0");
    int timeScale = RemoteConfigLoader.GetInt("TimeScale", 100);
    bool showChat = RemoteConfigLoader.GetBool("ShowChat", true);
}
```

Локальные дефолты флагов задаются в инспекторе у `RemoteConfigLoader`.
