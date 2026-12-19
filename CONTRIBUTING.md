# Contributing

Rules for code, commits, branches and pull requests in Cradle. The code rules describe what the existing code under `Assets/_Game/Scripts` already does; when in doubt, copy the style of the nearest existing file.

## Project layout

| Path | Contents |
|---|---|
| `Assets/_Game/Scripts` | All runtime code, one `Game` assembly (`Game.asmdef`). New package dependencies go into its references. |
| `Assets/_Game/Editor` | Custom inspectors, property drawers, editor windows (`Game.Editor.asmdef`, Editor only). |
| `Assets/_Game/Tests/EditMode` | EditMode tests (`Game.Tests.EditMode.asmdef`), see [Tests](#tests). |
| `Assets/_Game/ScriptableObjects` | Definitions and configs (assets). |
| `Assets/_Game/Prefabs`, `Scenes`, `Sprites`, `Animations` | Content. |
| `Documentation` | Architecture notes, e.g. [WindowArchitecture.md](Documentation/WindowArchitecture.md). |

Top-level script folders:

| Folder | What goes there |
|---|---|
| `Entities` | `Entity`, entity definitions, modules (`Modules`), control/AI, interactions, stats, status effects, units, factions. |
| `Infrastructure` | Application scope and scene flow (`App`), game lifetime scope and bootstrap (`Game`), systems (`Systems`), configs, persistence, pooling, querying, storage (catalogs/repositories), services, calculators. |
| `Items` | Item definitions, stacks, traits, inventory, equipment, crafting, enchanting, loot, shop, commands. |
| `Locations` | Location scenes, markers and the location lifetime scope (`Core`). |
| `MainMenu` | Main menu scope, view, controller and its sections (`Sections`). |
| `Quests` | Quest definitions, objectives, progress. |
| `Shared` | Code with no feature ownership: extensions, utils, attributes, small Unity helpers, `SLog`. |
| `UI` | UI scope (`Core`), UI systems, windows, views, view controllers, data aggregators, data formatters, common widgets. |

## Code style

The root `.editorconfig` encodes the formatting and naming rules below; Visual Studio and Rider apply it automatically.

### Namespaces and usings

- The namespace matches the folder path: `Assets/_Game/Scripts/Items/Crafting` → `namespace Assets._Game.Scripts.Items.Crafting`.
- Block-scoped namespaces (`namespace X { ... }`), not file-scoped.
- `using` directives go at the top of the file, outside the namespace, sorted alphabetically (so `Assets._Game...` comes before `System...`, `UnityEngine...`, `VContainer...`). Remove unused usings.
- Editor scripts in `Assets/_Game/Editor` mostly have no namespace; `StatModifierDrawer` is the exception (`Game.Stats.Editor`).

### Formatting

- 4 spaces, no tabs. Allman braces (opening brace on its own line) for types, members and blocks.
- Files are UTF-8 with BOM and CRLF in the working copy (git stores LF via `* text=auto`).
- One blank line between members; group fields at the top, then properties, constructor, public methods, private methods. Exception: a private helper called from only one method sits directly below that method (e.g. `TickEntity` right under `Tick`).
- Long constructor or method signatures put each parameter on its own line, with the base call on the last line:

```csharp
public LevelingSystem(
    IGlobalEventBus globalEventBus,
    EntityRepository repository,
    LevelingConfig levelingConfig) : base(globalEventBus, repository)
```

- Declare local variables with `var` whenever possible. Exceptions: `for` loop counters use `int` (`for (int i = 0; ...)`), and an explicit type is needed where `var` cannot work, e.g. a `null` initializer.
- Target-typed `new()` for field initializers: `private readonly List<IDisposable> _subscriptions = new();`
- Avoid named arguments; pass arguments positionally, bare `true` and `false` included.
- Prefer `for` loops over `foreach`/LINQ in per-frame code (systems, `Tick`). LINQ is fine in setup code, UI data aggregation and editor code.
- Comments are rare and explain *why*, not *what*. No `#region`. XML docs only on non-obvious public APIs.
- A comment explains non-obvious behavior of the code it sits on. It does not describe the change that introduced the code, the bug it fixes or logic that lives elsewhere: that belongs in the commit message and the pull request. Check: the comment must make sense to someone who never saw the old code.
  - Bad: `// One shared tick rate for all entities, so check it once per frame` (explains the fixed bug; the check before the loop is already visible).
  - Good: `// Rebuilt lazily on the next lookup` (explains why the field is set to `null` here).
  - Words such as *twice*, *too*, *again*, *otherwise*, *instead*, *now*, *no longer*, *anymore*, *still*, *never* and *previously* often compare the code with an older version of it. When a comment contains one, reread it against the final code alone and rewrite it if it only makes sense next to the old code.
- Prefer a clear method or variable name over a comment: a step that needs a description usually reads better as a well-named method.
- These rules cover every comment: `//` lines, XML docs on types and members, and enum members.
- A comment or summary does not restate the name, the signature or a standard pattern (`Try...` returns false on failure, `Get...` returns the value, a `bool Is...` property tells whether something holds). It names only what the reader cannot see from those.
  - Bad: `/// <summary>Returns false when the save cannot be read.</summary>` on `bool TryLoadSave(out Save save)`.
  - Good: `/// <summary><paramref name="save"/> is null when the slot is empty.</summary>` on the same method (a successful call can still return no save).
- Check: if the code reads just as clearly with the comment removed, remove it.

### Braces

- `if`, `else`, `for`, `foreach` and `while` always use braces on their own lines, even for a single statement and for guard exits:

```csharp
if (!entity.TryGetModule<InventoryModule>(out var inventoryModule))
{
    return;
}
```

- Methods always have a block body, even when they hold one line; no expression-bodied (`=>`) methods:

```csharp
public void Print()
{
    SLog.Log(123);
}
```

- Expression bodies (`=>`) stay allowed for read-only properties and lambdas: `public bool IsBound => Id != null;`
- Existing code does not follow every rule yet. When a change touches a file, bring the whole file to this style (braces, block-bodied methods, member order), not only the changed lines.

### Naming

| Element | Style | Example |
|---|---|---|
| Types, methods, properties, events, enum values | PascalCase | `InventoryModule`, `TryGetModule`, `IsCreated` |
| Interfaces | `I` + PascalCase | `IEntityModule`, `IGlobalEventBus` |
| Private and private serialized fields | `_camelCase` | `_levelingConfig`, `_statTemplate` |
| Protected fields (incl. `protected readonly`) | PascalCase | `GlobalEventBus`, `EntityRepository` |
| Public fields (data classes, definitions, event structs) | PascalCase | `public int SlotsAmount;` |
| Constants and `static readonly` fields | PascalCase | `private const float StopDistance = 0.1f;` |
| Parameters, locals | camelCase | `entityDefinition`, `resultingExperience` |
| C# events | Past tense or `...Requested`, no `On` prefix | `Changed`, `LevelChanged`, `AmountSelected` |
| Event handlers | `On` + event name | `OnInventorySlotChanged`, `OnAddExperienceRequested` |
| Abstract base classes | `...Base` suffix | `SystemBase`, `EntityModuleBase`, `UIViewBase<T>` |

Choosing names:

- Methods start with a verb followed by a clear object: `GetItems`, `ApplyDamage`, `TryGetModule`; not `Get`, `Items` or `Process`.
- Variables, fields and parameters say what they hold: `activeItems`, `targetLevelingModule`; not `active`, `list` or `tmp`. Short names are fine only for loop counters (`i`) and lambda parameters.

Role suffixes used across the project:

| Suffix | Meaning |
|---|---|
| `...Definition` | Authored data (ScriptableObject or `[Serializable]` class), e.g. `EntityDefinition`, `InventoryModuleDefinition`. |
| `...Config` | Global tuning ScriptableObject under `Configs`, e.g. `LevelingConfig`. |
| `...Catalog` | Lookup of definitions by id, e.g. `ItemDefinitionCatalog`. |
| `...Repository` | Runtime collection of live objects, e.g. `EntityRepository`. |
| `...Module` / `...ModuleFactory` | Entity module and the factory that builds it from its definition. |
| `...System` | Game logic over entities or global events. `...UISystem` for UI systems. |
| `...Service`, `...Provider`, `...Factory`, `...Calculator` | Injected helpers with the obvious role. |
| `...Model` | Runtime state object, e.g. `InventoryModel`. |
| `...Window`, `...View`, `...Widget` | UI MonoBehaviours. |
| `...WindowController`, `...ViewController` | UI controllers. |
| `...ViewData` / `I...ViewData` | UI data aggregators and their interfaces. |
| `...Formatter` | Turns domain data into UI text. |
| `...Extensions`, `...Utils` | Static helpers in `Shared`. |

### Classes and members

- Mark classes `sealed` unless they are meant to be inherited.
- Always write the access modifier (`private` included) on members.
- Immutable injected dependencies are `private readonly` fields assigned in the constructor.
- Properties with outside reads and inside writes use `{ get; private set; }`.
- Avoid local functions. Use a private method instead, unless the local function is really needed, e.g. it captures local state as a closure (like the `Bind` functions in `EntitySystemBase`).
- Small related types live in the same file as the main type: a module file holds the module, its entity events and its factory; a window controller file holds its arguments struct.

### Unity specifics

- Serialized fields are `private` with `[SerializeField]` on its own line above the field:

```csharp
[SerializeField]
private RectTransform _statsParent;
```

- Serialized auto-properties use `[field: SerializeField]` with `{ get; private set; }`.
- Plain public fields are fine on definition/data classes (`EntityModuleDefinition` subclasses, simple ScriptableObjects).
- Types used with `[SerializeReference]` must be `[Serializable]`.
- Unity messages (`Awake`, `OnEnable`, ...) are `private`, or `protected virtual`/`protected override` in base classes.
- Asset menus: `[CreateAssetMenu(menuName = "Definitions/...")]` for definitions, `"Configs/..."` for configs.
- Do not use `FindObjectOfType`-style lookups or static singletons; get references through DI or serialized fields. The one exception is `UIViewRenderUISystem`, which collects the scene's existing views once with `FindObjectsByType` at startup.

### Logging and errors

- Log through `SLog` (`SLog.Error`, `SLog.Warn`, `SLog.Info`, `SLog.Exception`), not `Debug.Log`.
- Throw `InvalidOperationException` (or a more specific exception) for broken setup that must not continue, e.g. a missing reference in a lifetime scope.
- Log and exception messages follow the comment rule: they state what is known at that spot (the failed operation and the values involved), not the behavior of code elsewhere or the history of a fix.
  - Bad: `Faction {factionName} is missing, so it is neutral to everyone` (describes what the relation resolver does with it later).
  - Good: `Faction {factionName} of entity {entityName} is missing from the faction relations table`.

## Design principles

These rules decide where state and logic live. Check a design against them before writing code: which class owns each piece of state, and how data flows between classes. A change that follows the style rules but breaks one of these still needs rework.

- **One source of truth.** Each piece of state is stored in exactly one place. Do not add a second collection, cache or flag that mirrors existing state: extra data about an element goes into the value the existing collection already holds, and anything that can be computed from the state is computed when needed.
  - Bad: a `Dictionary<string, Location>` of loaded locations, plus a `List<Location>` of the same locations for iteration and a `Dictionary<string, float>` of their idle times.
  - Good: one dictionary whose value holds the location and its idle time; iterate its `Values`.
- **The owner of a state change records it.** When one class is the only place that changes some state, it updates whatever depends on that state (or publishes an event) at the moment of the change. Do not scan all objects every frame to discover changes that only one class can make. Per-frame scans are for state that really changes every frame, such as positions.
  - Bad: a service moves entities between locations, and a per-frame loop checks the location of every entity to keep per-location lists up to date.
  - Good: the service updates the per-location entity sets in the same method that moves the entity.
- **Behavior lives with the data it describes.** A question about an object's own data (a predicate, a derived value) is a member of the type that holds that data, not a helper in the service or system that asks it. Systems still own game logic (see [Systems](#systems)); they ask objects about themselves instead of re-deriving their rules.
  - Bad: `EntityLifecycleSystem` compares `Time.time` with the despawn start time and delay of a `DespawnModule` to decide whether the entity should despawn.
  - Good: `DespawnModule.IsExpired`, which the system reads.
- **Extract instead of copying.** When two places need the same logic, move it into one method or type and call it from both. Before writing a helper, look for an existing one in `Shared` (`Extensions`, `Utils`) and in the base classes.
  - Bad: two classes each build an id with `Guid.NewGuid().ToString("N")`.
  - Good: both call `IdUtils.GenerateId()`.
- **Keep single-use simple code at its call site.** A short expression or check used in one place is written where it is used, not moved into a private method. Such a method removes no copy and makes the reader jump to see a one-line condition. Extract it when a second caller appears or when a name explains a longer step of the caller.
  - Bad: `private bool IsRegistered() => _registry.TryGetLoaded(_location.Definition.Id, out var location) && location == _location;`, called only from `Tick`.
  - Good: the condition written in the `if` of `Tick`.
- **Prefer identity the engine already provides.** Persisted ids of assets and scene objects come from Unity identity (asset GUID, `GlobalObjectId`), not from a random value stored in a serialized field: Ctrl+D, file copies and prefab instances copy stored values, so a stored random id ends up shared by several objects. More generally, before building a mechanism, check whether Unity or an existing project service already provides it.
- **Make invalid states impossible instead of detecting them.** When a bug comes from a design that allows invalid state (duplicate ids, two copies of the same data out of sync), change the design so that state cannot occur. Validation that finds and repairs such state afterwards is a fallback, not the fix.

## Architecture

### Dependency injection (VContainer)

- Lifetime scopes:
  - `AppLifetimeScope` (prefab set as the root scope in `VContainerSettings`): lives for the whole application and is the parent of every scene scope. Holds what survives scene changes: save storage, save slots, app settings, scene flow.
  - `MainMenuLifetimeScope` (MainMenu scene): main menu view, controller and sections.
  - `GameLifetimeScope` (Game scene): configs, global services, systems, entity/item/save features.
  - `UILifetimeScope` (UIRoot scene): UI systems, windows, view controllers, data aggregators, formatters.
  - `LocationLifetimeScope` (each location scene): location definition, markers and location systems.
- Registrations are grouped into private `Register...(IContainerBuilder builder)` methods per feature (`RegisterSystems`, `RegisterItemFeature`, ...). Add new registrations to the matching group.
- Services and systems are `Lifetime.Singleton`. Use `.AsImplementedInterfaces().AsSelf()` when the type is resolved both ways; systems use `.AsImplementedInterfaces()` only.
- Plain C# classes get dependencies through the constructor. MonoBehaviours use a private `[Inject] private void Construct(...)` method.
- Entry points (`AppBootstrap`, `GameBootstrap`, `SystemRunner`, `UIBootstrap`, main menu controllers) are registered with `RegisterEntryPoint`.

### Entities and modules

- An `Entity` is a container of modules. `EntityDefinition` (ScriptableObject) lists `EntityModuleDefinition`s (`[SerializeReference]`).
- Each module is an `EntityModuleBase` subclass holding the entity's state for one concern and publishing entity events (`Publish(new XChangedEvent(...))`).
- Each module has an `IEntityModuleFactory` that builds it from its definition and returns `null` when the definition has no such module. Factories that save state also implement `IEntityModulePersistence` (`Apply`/`Save` to `EntitySave`).
- Adding a module: definition class in `EntityDefinition.cs`, module + events + factory in `Entities/Modules/XModule.cs`, factory registration in `GameLifetimeScope.RegisterEntityModuleFactories`.

### Systems

- Game logic lives in systems, not in modules or MonoBehaviours. Systems are `sealed` and derive from `SystemBase` (global events only) or `EntitySystemBase` (entities matching an `EntityQuery`).
- Subscribe through the base helpers, which dispose subscriptions automatically: `TrackGlobalEvent<T>`, `TrackEntityEvent<T>`, `TrackEntityAdded`, `TrackEntityCreatedEvent`.
- Event handlers in systems are instance methods, never `static`, even when they use no instance data. Ignore "can be made static" suggestions for them.
- Per-frame work implements `ITickSystem`, `ILateTickSystem`, `IFixedTickSystem` or `IStartSystem`; `SystemRunner` dispatches them. `Update` in MonoBehaviours is only for view-side work (visuals, UI layout, movement components), not for game logic.
- Register every system in `GameLifetimeScope.RegisterSystems` (UI systems are picked up from the UI systems root; location systems go in `LocationLifetimeScope`).

### System isolation

The game is built from systems that know as little about each other as possible. A feature is one system, or a small group of systems, with its own state, services, events and requests; other features see only that public contract. Check: removing a feature touches only its own code, its registrations and the places that publish its requests; subscribers to its events simply stop receiving them.

- **Systems interact through requests and events.** A system asks another one to act by publishing a `...Request`, and learns what happened from a `...Event` (or from a callback carried in the request when the caller needs the result of its own request, as in `MoveEntityRequest`). A system never calls another system and never holds a reference to it.
  - Bad: `QuestSystem` rewards a quest by calling `LevelingModule.AddExperience` itself, past the experience rules of `LevelingSystem`.
  - Good: `QuestSystem` publishes `AddExperienceRequest`, and `LevelingSystem` handles it like experience from any other source.
- **A service belongs to its system.** A service that holds or changes a feature's state (`WorldLocationService`, `CraftingService`, `SaveService`) is used only by the systems of that feature. Other features send a request instead. Read-only lookups are fine from any feature through the service's narrowest read-only interface: `LootSystem` and `CameraFollowSystem` ask `ILocationRegistry` about loaded locations, and never get `WorldLocationService` itself.
  - Bad: a crafting view controller calls `CraftingService.Craft`.
  - Good: the view controller publishes `CraftRequest`; `CraftingSystem` checks it and calls `CraftingService.Craft`.
- **Shared infrastructure is not a feature service.** Catalogs, `EntityRepository`, configs, `IGlobalEventBus`, `PoolService` and `SLog` serve every feature and can be injected anywhere.
- **One system writes each piece of state.** This applies [The owner of a state change records it](#design-principles) to features: if two systems need to change the same state, one of them owns it and the other sends it a request.
- **Requests and events are the feature's contract.** They are declared next to their owner (see [Events](#events)); the owner of a request is the system that handles it. Another feature depends on these types only, not on the feature's internal classes.
- **A request has one handler, an event has any number of subscribers.** The publisher of an event does not know who listens, and a subscriber does not rely on another subscriber having handled the same event first. When the order matters, the first system publishes a follow-up event and the second one subscribes to it.
- **A new feature does not edit other features.** Adding a feature means adding its systems, events, requests and registrations. If it needs a change inside another feature's system (a new `switch` case, a call into the new code), add an event or request to that feature instead, so the next feature can use it too.
- **Test a system through its contract.** A system's tests publish its requests and events and assert the events and state it produces, without creating other gameplay systems. A test that needs another system to pass shows a dependency that should be a request or event.

### Events

- Global events implement `IGlobalEvent` and go through `IGlobalEventBus`; entity events implement `IEntityEvent` and go through the entity.
- Events are `public readonly struct`s declared next to the system or module that owns them.
- Naming: something that happened is `...Event` in past tense (`DamageAppliedEvent`, `EntitySpawnedEvent`); a command asking a system to act is `...Request` (`SpawnEntityRequest`, `WindowOpenRequest`).
- Systems talk to each other through events and requests, not direct references (see [System isolation](#system-isolation)).

### UI

- Follows [WindowArchitecture.md](Documentation/WindowArchitecture.md): window → window controller → view controller → view, with a data aggregator (`...ViewData`) providing view data.
- Window controllers are marked with `[Window(WindowId.X, ...)]` and registered automatically; views, view controllers and data aggregators are registered in `UILifetimeScope`.
- Windows are opened by publishing `WindowOpenRequest`/`WindowToggleRequest`, never by referencing the window directly.

### Data and persistence

- Authored content is ScriptableObjects derived from `GuidScriptableObject` and looked up by id through catalogs.
- Scene objects whose state is saved carry a `PersistentSceneId` component and use its id; the editor writes it, as it does for `GuidScriptableObject` assets. The id names the game object, not a component, so a component that saves state under it adds its own key prefix.
- UI and other long-lived consumers reference runtime entities by `EntryRef` (usually `IReadOnlyObservableData<EntryRef>`), not by holding the `Entity`.
- Global tuning values go into a `...Config` and are exposed through `GameConfigReferences`.
- Game progress goes through `SaveService`, which keeps the save of the active save slot chosen in the main menu (`SaveSlotService`); custom data types need an `IDataCodec`. Settings shared by all save slots, such as window positions, go through `AppSettingsService`.

## Tests

- EditMode tests live in `Assets/_Game/Tests/EditMode` (`Game.Tests.EditMode.asmdef`), one folder per module, e.g. `Tests/EditMode/Items`. Test namespaces follow the folder path like the rest of the code.
- Test names follow `Method_Condition_ExpectedResult`, e.g. `Add_InventoryFull_ReturnsPartialAmount`. Each test arranges, acts and asserts in that order.
- Build test data in memory: `ItemTestContext` creates item definitions, containers and an isolated catalog, and destroys the definitions in `TearDown`. Do not depend on project assets.
- A test that exposes a bug which is not fixed yet stays in the suite with `[Ignore("Known bug: ...")]`; remove the attribute together with the fix.
- Run tests from the Test Runner window, or in batchmode with the editor closed: `Unity.exe -batchmode -projectPath <project> -runTests -testPlatform EditMode -testResults <file>`.

## Git

### Branches

- `master` is protected. All work goes through a branch and a pull request.
- Branch names: `feature/<topic>`, `fix/<topic>`, `refactor/<topic>`, `upgrade/<topic>`, `docs/<topic>`, `test/<topic>` (tests only), `chore/<topic>` (project settings, package updates, cleanup, CI). Use short kebab-case topics, e.g. `upgrade/unity-6.7`, `refactor/remove-corescripts`.
- One task per branch. Delete the branch after merge.

### Commits

- Subject: imperative mood, capitalized, no trailing period, about 70 characters at most.
- Optional body after a blank line: one sentence or 2–3 short bullets with only the essentials.
- One logical change per commit. Commit `.meta` files together with their assets; never commit `Library`, `Logs`, `obj`, `UserSettings` or builds.
- Reserialization by Unity (settings, metas) goes into its own commit.
- No mentions of AI tools: no AI attribution or co-author trailers in commits, and no AI mentions in branch names, pull requests, code comments or docs.

```
Remove CoreScripts folder

- Move CooldownCounter to Shared and SafeAreaLimiter to UI/Common
- Move used enumerable helpers to EnumerableExtensions
- Delete unused classes
```

```
Update project settings reserialized by Unity 6.7
```

### Pull requests

- Open a PR from the branch into `master` and fill in the template.
- The project owner reviews and merges. Pull requests into `master` are squashed, so `master` gets one commit per task; the squash commit follows the commit format above.
- Pull requests into an intermediate branch use a regular merge when other branches are based on it: a squash would hide their commits and cause conflicts later.
- Before requesting review: the project compiles in the editor without new errors or warnings, and the changed scenes/prefabs were opened and checked.
