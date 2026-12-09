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
- рекламу;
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
| `funnel.js` | HTML-воронка `start_loading` / `loaded` до старта Unity, пишет `game loaded` / `game ready` в консоль. С 1.9.0 — `gameplay_start` при первом gameplay start (C2P), с 1.10.0 — события рекламы, с 1.10.1 `loaded` несёт момент загрузки Unity, а не момент отправки, с 1.11.0 — плашка для заблокированных сайтов (с 1.12.0 — незаметная) |
| `HtmlFunnel.jslib` | общий `player_id` у HTML и C# |
| `RemoteConfigLoader` | только получает флаги |
| `PeepsSession` | плашка-ссылка, когда сервер заблокировал сайт |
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

## Плашка для заблокированных сайтов

С 1.11.0, с 1.12.0 — незаметная. Сайт, который перезалил игру, можно отрезать на сервере. Тогда его игроки
видят во всю страницу плашку (например, «Play now!»). Закрыть её нельзя, клик открывает твою ссылку
(например, на страницу игры на Playgama). По умолчанию плашки нет нигде. Она появляется только на сайтах,
которые ты сам внёс в список на сервере.

Снаружи это не похоже на блокировку:

- сервер отвечает обычным `200` и `{"success":true,"session":"…"}`, как на успешную отправку аналитики;
- ссылка и тексты лежат внутри `session` в закодированном виде, в Network их не видно;
- в коде билда нет слов вроде «blocked», «pirate», «play here», текстов плашки и комментариев о ней;
- в консоль ничего не пишется.

Формат `session`: base64 от JSON `{"u":"<ссылка>","t":"<заголовок>","x":"<строка под ним>","b":"<кнопка>"}`,
каждый байт которого XOR `(i*31+7)&255`, где `i` — номер байта.

Как это работает:

1. `funnel.js` (шаблон 7+) показывает плашку уже на первом запросе `start_loading`, до старта Unity.
2. Без `funnel.js` плашку показывает игра: `RemoteConfigLoader`, `AnalyticsManager` и `AnalyticsFunnel`
   передают ответы в `PeepsSession`. В WebGL плашка рисуется в HTML (`HtmlFunnel.jslib`), в Editor — IMGUI-заглушка.
3. После такого ответа аналитика больше не шлёт запросы с этой страницы. Флаги берутся из кэша или значений по умолчанию.

Без ссылки `http(s)` плашки нет: запросы просто прекращаются.

На peepsgames.com:

- список сайтов — карта `$pirate_site` в nginx (`sites-enabled/servercfg`);
- ответ собирает `/var/www/play_here/session.php`;
- ссылка лежит в `/var/www/play_here/<папка игры>.json`, если файла нет — в `default.json`:

```json
{"url":"https://playgama.com/game/...","title":"Play now!","text":"","button":"PLAY"}
```

Свой сервер должен отвечать так же, с CORS по `Origin` запроса, и пропускать preflight `OPTIONS`.

Из кода:

```csharp
PeepsSession.Closed                       // сервер закрыл сессию этого сайта
PeepsSession.OnClosed += info => Pause();  // один раз, например поставить игру на паузу
PeepsSession.Show(new PeepsSession.Info { u = "https://...", t = "Play now!", b = "PLAY" }); // проверить вручную
```

Работает только в билдах с 1.12.0. Билды 1.11.0 ждали старый ответ 403 и плашку не покажут.
Копии игры, которые уже лежат на чужих сайтах, тоже не покажут.

## Реклама

С 1.10.0 `funnel.js` сам шлёт события рекламы. По ним в админке строятся карточки «Вызовы рекламы» и «Реклама не показана».
Перехватываются:

- Playgama Bridge — состояния `interstitial` / `rewarded` / `banner`;
- `PokiSDK.commercialBreak()` / `rewardedBreak()`;
- Yandex `ysdk.adv.showFullscreenAdv()` / `showRewardedVideo()`;
- CrazyGames `SDK.ad.requestAd()`.

На странице с Playgama Bridge считается только Bridge: он сам вызывает SDK площадки. Каждый показ даёт `request`,
потом `shown` (у реварда ещё `rewarded`) или:

- `failed` — площадку спросили, реклама не показалась: ошибка, нет рекламы, блокировщик, лимит площадки;
- `skipped` — SDK отказал сам, не спрашивая площадку. Например, у Bridge не прошла пауза между интерстишлами.

«Реклама не показана» = `failed / (request − skipped)`.

Реклама мимо этих SDK — события из игры (только WebGL с `funnel.js` 1.10.0+):

```csharp
AnalyticsFunnel.Instance.AdEvent("rewarded", "request");
AnalyticsFunnel.Instance.AdEvent("rewarded", "shown");
AnalyticsFunnel.Instance.AdEvent("rewarded", "rewarded");
AnalyticsFunnel.Instance.AdEvent("rewarded", "failed", "no_fill");
```

Сервер принимает их в `Games/<папка>/funnel.php` (`funnel_name` = `ADS_`). В список воронок они не попадают.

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
