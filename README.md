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
| `funnel.js` | HTML-воронка `start_loading` / `loaded` до старта Unity, пишет `game loaded` / `game ready` в консоль. С 1.9.0 — `gameplay_start` при первом gameplay start (C2P), с 1.10.0 — события рекламы, с 1.10.1 `loaded` несёт момент загрузки Unity, а не момент отправки, с 1.11.0 — плашка «Play here!» |
| `HtmlFunnel.jslib` | общий `player_id` у HTML и C# |
| `RemoteConfigLoader` | только получает флаги |
| `PeepsPlayHere` | плашка «Play here!», когда сервер заблокировал сайт |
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

## «Play here!» (заблокированные сайты)

С 1.11.0. Сайт, который перезалил игру, можно отрезать на сервере. Тогда его игроки видят во всю страницу
плашку «Play here!». Закрыть её нельзя, клик открывает твою ссылку (например, реферальную на Playgama).
По умолчанию плашки нет нигде. Она появляется только на сайтах, которые ты сам внёс в список на сервере.

Как это работает:

1. Сервер отвечает на любой запрос с такого сайта (Origin или Referer) кодом `403` и JSON:

```json
{"peeps_blocked":1,"url":"https://playgama.com/...","title":"Play here!","text":"","button":"PLAY"}
```

2. `funnel.js` (шаблон 6+) показывает плашку уже на первом запросе `start_loading`, до старта Unity.
3. Без `funnel.js` плашку показывает игра: `RemoteConfigLoader`, `AnalyticsManager` и `AnalyticsFunnel`
   передают ответ в `PeepsPlayHere`. В WebGL плашка рисуется в HTML (`HtmlFunnel.jslib`), в Editor — IMGUI-заглушка.
4. После такого ответа аналитика больше не шлёт запросы с этой страницы. Флаги берутся из кэша или значений по умолчанию.

Без `url` (или если ссылка не `http(s)`) плашки нет: запросы просто блокируются.

Поля JSON: `url` — куда ведёт клик; `title` — заголовок (по умолчанию `Play here!`); `text` — строка под ним
(необязательно); `button` — надпись на кнопке (по умолчанию `PLAY`).

На peepsgames.com список сайтов — карта `$pirate_site` в nginx (`sites-enabled/servercfg`). Ссылка лежит в
`Games/<папка игры>/play_here.json`, если файла нет — в общем `Games/play_here.json`. Свой сервер должен
отвечать так же: `403`, этот JSON, CORS с `Origin` запроса. Иначе браузер не даст прочитать ответ.
Preflight `OPTIONS` должен проходить.

Из кода:

```csharp
PeepsPlayHere.IsBlocked                      // сервер заблокировал этот сайт
PeepsPlayHere.Blocked += info => Pause();     // один раз, например поставить игру на паузу
PeepsPlayHere.Show(new PeepsPlayHere.Info { url = "https://..." }); // показать вручную / проверить
```

Работает только в билдах с 1.11.0. Копии игры, которые уже лежат на чужих сайтах, плашку не покажут.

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
