---
name: peeps-analytics-setup
description: Подключает Unity-проект к BetterAnalytics (peeps-analytics, пакет com.peeps.analytics, аналитика PeepsGames) целиком — пакет, Host и Game Folder, объект Analytics, WebGL-шаблон с funnel.js, Remote Config, gameplay start (C2P), рекламу, воронки уровней и проверку. Используй, когда просят подключить, добавить или интегрировать peeps-analytics / BetterAnalytics / аналитику PeepsGames, настроить для неё воронку, remote config или C2P, или проверить, что подключено всё. Подходит любой ИИ: шаги описаны через файлы проекта и меню Unity.
---

# Подключение Unity-проекта к peeps-analytics (BetterAnalytics)

Цель — подключить всё, что даёт пакет, и показать пользователю, что работает. После подключения в админке
PeepsGames видны:
- онлайн, игроки, плейтайм, удержание;
- время загрузки (Game Loading / Game Ready) и FPS;
- C2P;
- реклама: вызовы по типам и доля непоказанной;
- воронки и «Уровни»;
- удалённые флаги (Remote Config) и A/B-тесты на них.

Работай по шагам, после каждого — короткий итог. Чего-то не можешь сделать сам (например, нажать меню в Unity) —
запиши это в список ручных действий и выдай его в конце.

## 0. Перед началом — выясни, не угадывай

1. **Проект.** Корень Unity-проекта содержит `Assets/`, `Packages/manifest.json` и `ProjectSettings/`. Нужна
   Unity 2021.3 или новее (версия в `ProjectSettings/ProjectVersion.txt`).
2. **Host и Game Folder.** Спроси у пользователя:
   - Host — домен сервера аналитики, например `peepsgames.com`;
   - Game Folder — имя игры на сервере, например `MyGame`.

   Папка игры заводится на сервере его владельцем, сам её не придумывай. Если папки ещё нет, подключай всё
   остальное, а в конце напиши, что данные пойдут после того, как игру заведут на сервере.
3. **Площадки и SDK.** Узнай, на какие площадки идёт игра: Poki, Yandex, CrazyGames, Playgama Bridge, свой сайт.
   Проверь, какие SDK уже есть в проекте: `PokiUnitySDK`, `YandexGame` / `YaGames`, `CrazySDK`, `Playgama` / `Bridge`.
4. **Старые копии скриптов.** Поищи в `Assets/` файлы `AnalyticsManager.cs`, `AnalyticsFunnel.cs`,
   `RemoteConfigLoader.cs`, `HtmlFunnelJs.cs`, `PlayerNickname.cs`. Если они есть, это старая копия с теми же
   именами классов. Проект с ней скомпилируется (с предупреждением CS0436), но код игры будет вызывать копию, а не
   пакет. Если на сцене окажутся оба объекта, аналитика уйдёт дважды. Остановись и спроси пользователя:
   - перейти на пакет — копия удаляется, вызовы в коде остаются, они совместимы;
   - оставить копию и подключить только недостающее, например `funnel.js`.
5. **Управление редактором.** Если ты можешь управлять открытым редактором Unity (Unity MCP, выполнение кода
   в редакторе), шаги с меню делай сам: `EditorApplication.ExecuteMenuItem("<пункт>")`. Если нет — правь файлы,
   а пункты меню добавь в список ручных действий.
6. **Git.** Если проект в git, работай в отдельной ветке. Не коммить и не пушь без просьбы пользователя.

## 1. Пакет

В `Packages/manifest.json`, в `dependencies`, добавь строку, если её ещё нет:

```json
"com.peeps.analytics": "https://github.com/gazindr/peeps-analytics.git#v1.10.0"
```

Тег (`#v1.10.0`) — последний релиз из https://github.com/gazindr/peeps-analytics/tags. С тегом сборки
воспроизводимы, обновление — смена тега.

Файлы пакета после импорта лежат в `Library/PackageCache/com.peeps.analytics@*/`. **Не правь их**: при
обновлении всё затрётся.

## 2. Host и Game Folder

Создай или обнови `ProjectSettings/BetterAnalytics.json`:

```json
{ "serverHost": "peepsgames.com", "gameFolder": "MyGame" }
```

- **Host** — только домен: без `https://`, пути и слеша. `funnel.js` сам ходит по `https://`. Со схемой
  или путём на Яндексе запросы становятся относительными, и CDN отвечает 405.
- **Game Folder:** до 64 символов, первый — буква или цифра, дальше буквы, цифры, `_ - .`.

Затем в Unity: **BetterAnalytics → Game Folder → Apply**. Apply пишет оба значения в объекты сцены, в префабы
`Analytics` / `SDK` / `RemoteConfig` и во все `funnel.js` шаблонов.

## 3. WebGL-шаблон и funnel.js

`funnel.js` — HTML-воронка загрузки: шаги `start_loading`, `loaded`, `gameready`, `gameplay_start`. Она
стартует до Unity, поэтому её нужно подключить в `index.html` шаблона.

1. **Нужен свой WebGL-шаблон.** В `ProjectSettings/ProjectSettings.asset` должна быть строка
   `webGLTemplate: PROJECT:<Имя>` и папка `Assets/WebGLTemplates/<Имя>/` с `index.html`.
   - Если стоит `APPLICATION:Default` или `APPLICATION:Minimal`, сделай свой шаблон: скопируй
     `<папка Unity>/Editor/Data/PlaybackEngines/WebGLSupport/BuildTools/WebGLTemplates/Default` в
     `Assets/WebGLTemplates/<Имя>` и выбери его (Player Settings → WebGL → Resolution and Presentation или
     строка `webGLTemplate` выше).
   - У площадок часто есть свой шаблон (Poki, Playgama Bridge). Тогда используй его.
2. **funnel.js в шаблоне.** Пакет при импорте сам кладёт `funnel.js` в активный шаблон. Иначе:
   **BetterAnalytics → Install funnel.js into WebGL template**.
3. **Подключение в HTML.** **BetterAnalytics → Connect funnel.js in HTML** ставит первой строкой в `<head>`:

   ```html
   <script src="./funnel.js"></script>
   ```

4. **Без редактора:**
   - скопируй `Library/PackageCache/com.peeps.analytics@*/Editor/FunnelTemplate/funnel.js.txt` в
     `Assets/WebGLTemplates/<Имя>/funnel.js`;
   - впиши в нём `var SERVER_HOST = '<host>';` и `var GAME_FOLDER = '<folder>';`;
   - вставь тег выше первым элементом `<head>`.
5. **Несколько шаблонов** (разные площадки) — в каждом свой `funnel.js` и свой тег.
6. **Не правь `funnel.js` руками сверх Host / Folder.** Нетронутые копии пакет обновляет сам; правленые
   пропускает с предупреждением, и новые возможности до них не дойдут.

## 4. Объект Analytics

1. Открой первую сцену сборки — `EditorBuildSettings.scenes[0]`, загрузочную.
2. Выполни **BetterAnalytics → Add Analytics object to scene**. На сцену добавится объект с `AnalyticsManager` и
   `AnalyticsFunnel`; он переживает смену сцен (`DontDestroyOnLoad`), Host и Folder подставятся сами.
3. Сохрани сцену.

Объект нужен один, в первой сцене. Если игра может стартовать с разных сцен, всё равно ставь его только в
загрузочную. `sendInterval` (пульс плейтайма) оставь 15 с.

Что объект делает сам:
- пульсы с плейтаймом и FPS → `analytics.php`;
- шаг `HTML_ / gameready`, когда игра готова;
- версия игры — из Player Settings → Version.

## 5. Remote Config

1. В той же первой сцене выполни **BetterAnalytics → Add Remote Config object to scene**. Добавится
   `RemoteConfigLoader`, и создастся `Assets/BetterAnalytics/RemoteConfigActions.cs`, если его ещё нет.
2. `RemoteConfigLoader` (пакет) только скачивает флаги. Игровую логику в него не пиши.
3. `RemoteConfigActions` (скрипт проекта) применяет флаги. Он подписан на `RemoteConfigLoader.ConfigUpdated`,
   значения читаются так:

   ```csharp
   bool showChat = RemoteConfigLoader.GetBool("ShowChat", true);
   int coins = RemoteConfigLoader.GetInt("StartCoins", 100);
   float speed = RemoteConfigLoader.GetFloat("Speed", 1f);
   string mode = RemoteConfigLoader.GetString("Mode", "default");
   ```

4. Вторым аргументом всегда передавай дефолт: без сети и до загрузки конфига игра должна работать как раньше.
   Флаги заводятся во вкладке **Remote Config** админки, там же на них ставятся A/B-тесты.
5. Не переводи существующие настройки игры на флаги сам. Спроси, какие параметры пользователь хочет менять
   удалённо, и добавь только их.

## 6. Gameplay start (C2P)

C2P — доля запусков, которые от начала загрузки дошли до игры. `funnel.js` сам ловит первый gameplay start
у этих SDK:
- `PokiSDK.gameplayStart()`;
- CrazyGames `SDK.game.gameplayStart()`;
- Yandex `GameplayAPI.start()`;
- Playgama Bridge `gameplay_started` / `level_started`.

Код трогать не нужно.

Если игра стартует без этих SDK или вызывает их не там, где реально начинается игра, найди этот момент (первый
запуск уровня, первое управление после загрузки) и добавь:

```csharp
AnalyticsFunnel.Instance?.GameplayStart(); // засчитывается только первый вызов за запуск
```

## 7. Реклама

Карточки «Вызовы рекламы» и «Реклама не показана» в админке строятся из событий, которые `funnel.js` (пакет
1.10.0 и новее) шлёт сам. Он перехватывает рекламу этих SDK:
- Playgama Bridge — состояния `interstitial` / `rewarded` / `banner`;
- `PokiSDK.commercialBreak()` / `rewardedBreak()`;
- Yandex `ysdk.adv.showFullscreenAdv()` / `showRewardedVideo()`;
- CrazyGames `SDK.ad.requestAd()`.

Код трогать не нужно. Если на странице есть Playgama Bridge, считается только он: Bridge сам вызывает SDK площадки.

Если реклама идёт мимо этих SDK (своя сеть, нативный плагин), найди её вызовы и добавь события:

```csharp
AnalyticsFunnel.Instance?.AdEvent("interstitial", "request");   // игра попросила рекламу
AnalyticsFunnel.Instance?.AdEvent("interstitial", "shown");     // реклама открылась
AnalyticsFunnel.Instance?.AdEvent("rewarded", "rewarded");      // награда выдана
AnalyticsFunnel.Instance?.AdEvent("rewarded", "failed", "no_fill"); // площадка ничего не показала
```

Типы: `interstitial`, `rewarded`, `banner`. События: `request`, `shown`, `rewarded`, `failed` (площадку спросили,
реклама не показалась), `skipped` (SDK отказал сам, не спрашивая площадку, например пауза между рекламой). Для
рекламы перечисленных SDK не вызывай: она посчитается дважды.

## 8. Воронки: уровни, обучение, магазин

```csharp
AnalyticsFunnel.Instance?.SetFunnel("Level3", "Start");   // текстовый шаг
AnalyticsFunnel.Instance?.SetFunnel("Level3", 12);        // номер шага
```

- Шаг: до 64 символов, первый — буква или цифра, дальше буквы, цифры, `_ - .`. Имя воронки — короткое,
  без пробелов.
- Один вызов на событие, не в `Update`. Повторы безопасны: что считать уникальным (игрок / сессия / день),
  задаётся в админке.
- **Уровни.** Раздел «Уровни» в админке читает воронки `Level*`. Найди менеджер уровней проекта и добавь вызовы,
  не меняя логику игры:

  | Шаг | Когда |
  | --- | --- |
  | `Level{N} / Awake` | загрузилась сцена уровня (необязательно) |
  | `Level{N} / Start` | уровень начался — по этому шагу считается «дошли до уровня» и время на нём |
  | `Level{N} / 1, 2, 3…` | пройден чекпоинт или этап |
  | `Level{N} / Finish` | уровень пройден |

  `N` — постоянный номер уровня. Он не должен меняться при перестановке уровней в меню, иначе история
  смешается.
- **Обучение:** `Tutorial / 1, 2, 3…` — по шагу на каждую подсказку. **Покупки:** отдельные воронки,
  например `Shop / Open`, `Shop / Buy_<id>`. Рекламу воронками не считай — она считается сама (шаг 7).
- `AnalyticsManager.Instance.SendCustomEvent(...)` существует, но кастомные флаги админка сейчас не показывает.
  Для событий используй воронки.

## 9. Версия и площадки

- **Версия.** Player Settings → Version (`Application.version`) уходит с каждым событием, а при сборке
  вшивается в `funnel.js`. Повышай её на каждом релизе: админка сравнивает версии и отмечает выходы на графиках.
- **CrazyGames.** Сборка для неё не должна обращаться к серверу аналитики. Нужен отдельный шаблон с пустым
  `SERVER_HOST`, а `AnalyticsManager` и `RemoteConfigLoader` в такой сборке выключены. Если у проекта есть свой
  процесс сборки под CrazyGames, следуй ему.
- **Яндекс.** Host только доменом (шаг 2).
- **Playgama Bridge.** Пакет 1.9.1 и новее трогает `bridge` только после `initialize()`, ошибок в консоли
  площадки не будет.

## 10. Проверка

1. Консоль Unity без ошибок компиляции.
2. **Play Mode:** в консоли `Analytics inited: https://<host>/Games/<folder>/analytics.php`.
3. **WebGL-сборка в браузере.** В консоли `[HTML funnel] … game loaded … game ready`. В сети запросы:
   - `funnel.php`: `start_loading` → `loaded` → `gameready` → `gameplay_start`;
   - `analytics.php` примерно раз в 15 с;
   - `config.json`;
   - при показе рекламы — `funnel.php` с `ADS_`, в консоли `[HTML funnel] ad interstitial request (…)`.
4. **Админка** (если игра заведена на сервере): у игры появились онлайн и игроки, в воронке `HTML_` — шаги
   загрузки, во вкладке «Воронка» — `Level*`, в разделе «Реклама» — вызовы после первого показа рекламы.

## 11. Итог для пользователя

Коротко перечисли:
- что подключено и в каких файлах;
- что осталось нажать в Unity, если ты не управлял редактором;
- что нужно от владельца сервера, если папки игры ещё нет;
- что ты не менял: игровую логику, файлы пакета, коммиты.

## Нельзя

- Придумывать Host / Game Folder и слать на сервер чужие или личные данные.
- Править файлы пакета в `Library/PackageCache`.
- Менять игровую логику сверх вызовов аналитики. Все вызовы — через `?.`: игра должна работать и без объекта
  Analytics.
- Удалять старые копии скриптов без согласия пользователя.
- Коммитить, пушить и выкладывать сборки без просьбы.
