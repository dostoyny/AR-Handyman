# AR-Handyman

<p align="center">
  <strong>Micro-SaaS AR-утилита для ремонта и DIY — Meta Quest 3</strong><br>
  <em>Виртуальный лазерный уровень | Сетка плитки 3D | Пространственная линейка</em>
</p>

---

## Обзор

AR-Handyman — это приложение смешанной реальности (Mixed Reality) для Meta Quest 3, разработанное для домашних мастеров, ремонтников и DIY-энтузиастов. Приложение проецирует виртуальные инструменты прямо на реальные поверхности черезPassthrough-режим, позволяя:

- **Виртуальный лазерный уровень** — проецирует лазерные линии по трём осям на любой поверхности с привязкой к Spatial Anchor.
- **Сетка плитки 3D** — процедурная сетка с настраиваемыми размерами плитки и швов для планирования облицовки.
- **Пространственная линейка** — точные измерения расстояний между точками в 3D-пространстве.

Бизнес-модель: подписка **$5/мес** через Meta Platform Billing API.

---

## Стек технологий

| Компонент | Технология | Версия |
|-----------|-----------|--------|
| Движок | Unity | 2023.2 LTS |
| Рендеринг | URP (Forward+) | 17.x |
| XR фреймворк | OpenXR + XR Interaction Toolkit | 1.12 / 3.0 |
| SDK | Meta XR SDK All-in-One | 65.x |
| Язык | C# | .NET Standard 2.1 |
| Целевое устройство | Meta Quest 3 | Snapdragon XR2 Gen 2 |
| Ввод | Ручной трекинг + Touch Plus Controllers | — |
| Биллинг | Meta Platform Billing API | — |

---

## Структура проекта

```
AR-Handyman/
├── Assets/
│   ├── Plugins/
│   │   └── Android/
│   │       └── AndroidManifest.xml      # Манифест с пермишенами Quest 3
│   ├── Resources/                        # Ресурсы UI-иконок, префабов
│   ├── Scenes/
│   │   └── MainMR.unity                  # Главная MR-сцена
│   ├── Scripts/
│   │   ├── Core/
│   │   │   └── SpatialAnchorManager.cs   # CRUD + персистентность якорей
│   │   ├── Tools/
│   │   │   ├── LaserLevelController.cs   # 3-осевой лазерный уровень
│   │   │   └── GridRenderer.cs           # Процедурная сетка плитки
│   │   ├── UX/                           # (UX-скрипты, меню)
│   │   └── Services/
│   │       └── MicroSaaSEntitlementCheck.cs  # Проверка подписки
│   └── URP/
│       └── URP_RenderPipelineAsset.asset # Конфиг URP
├── Packages/
│   └── manifest.json                     # Зависимости (Meta SDK, OpenXR, XRI)
├── ProjectSettings/                       # Конфигурация проекта Unity
│   ├── ProjectVersion.txt
│   ├── EditorBuildSettings.asset
│   ├── ProjectSettings.asset
│   ├── QualitySettings.asset
│   └── GraphicsSettings.asset
├── .github/
│   └── workflows/
│       └── build-quest3.yml               # CI/CD для автоматической сборки APK
├── .gitignore
└── README.md                              # Этот файл
```

---

## Быстрый старт

### Требования

1. **Unity Hub** + **Unity 2023.2.20f1** (LTS)
2. **Meta Quest Link** или **Meta Quest Developer Hub (MQDH)**
3. **Meta Quest 3** с включённым Developer Mode
4. **Android SDK** (API Level 32, устанавливается через Unity Hub → Android Build Support)
5. **Аккаунт Meta Developer** с приложением в Dashboard

### Шаг 1. Создайте репозиторий на GitHub

```bash
# 1. Клонируйте этот репозиторий
gh repo create AR-Handyman --private --clone

# 2. Скопируйте файлы проекта в репозиторий
# (или инициализируйте прямо в папке)
cd AR-Handyman
git init
git add .
git commit -m "Initial commit: AR-Handyman v1 source"
git branch -M main
git remote add origin https://github.com/ВАШ_ПРОФИЛЬ/AR-Handyman.git
git push -u origin main
```

### Шаг 2. Откройте проект в Unity

```bash
# macOS
/Applications/Unity\ Hub.app/Contents/MacOS/Unity\ Hub

# Windows
"C:\Program Files\Unity Hub\Unity Hub.exe"
```

1. В Unity Hub нажмите **Open** → выберите папку `AR-Handyman`
2. Unity автоматически определит Editor Version из `ProjectSettings/ProjectVersion.txt`
3. Дождитесь импорта всех пакетов из `manifest.json` (Meta SDK, OpenXR, XRI, URP)

### Шаг 3. Настройка Meta XR Plugin

1. **Edit → Project Settings → XR Plug-in Management**
2. В разделе **Android** включите:
   - **Oculus** (Meta XR Plugin)
3. Перейдите в **Meta XR > Simulation** — настройте Passthrough для Editor
4. **Edit → Project Settings → Player → Android**:  
   - Other Settings → Minimum API Level: **Android 10.0 (API level 29)**
   - Other Settings → Target API Level: **Automatic (highest installed)**
   - Other Settings → Scripting Backend: **IL2CPP**
   - Other Settings → Target Architectures: **ARM64**
   - Other Settings → Internet Access: **Require**
   - Identification → Package Name: `com.arhandyman.app`
   - Resolution and Presentation → Default Orientation: **Landscape Left**

### Шаг 4. Настройка OpenXR Interaction Profile

1. **Edit → Project Settings → XR Plug-in Management → OpenXR**
2. В разделе **Interaction Profiles** добавьте:
   - **Oculus Touch Controller Profile**
   - **Meta Quest Touch Plus Controller Profile**
   - **Microsoft Hand Interaction Profile** (для ручного трекинга)
3. Убедитесь, что **Hand Tracking Support** включён в **Meta XR Settings**

### Шаг 5. Настройка Passthrough (Mixed Reality)

1. В иерархии сцены **MainMR.unity**:
   - Добавьте **OVRCameraRig** (из Meta XR SDK)
   - Добавьте **OVRPassthrough** → включите **Passthrough Layer**
   - Добавьте **OVRManager** (если отсутствует)
2. Убедитесь, что камера имеет:
   - **Render Type**: Passthrough
   - **Background Type**: Solid Color (альфа = 0)

### Шаг 6. Настройка биллинга (опционально)

1. Зайдите в [Meta Developer Dashboard](https://dashboard.oculus.com/)
2. Создайте приложение типа **App Lab**
3. Добавьте IAP (In-App Purchase) SKU: `ar_handyman_pro_monthly`
4. В проекте Unity обновите `_productSku` в `MicroSaaSEntitlementCheck.cs`

### Шаг 7. Сборка APK

1. **File → Build Settings**
2. Platform: **Android**
3. Добавьте сцену `Assets/Scenes/MainMR.unity`
4. **Build Settings → Player Settings** → проверьте все настройки (шаг 3)
5. Нажмите **Build** → выберите папку для APK
6. Или **Build and Run** для немедленной установки на подключённый Quest 3

```bash
# Альтернативно: командная сборка (для CI/CD)
"/path/to/Unity" -quit -batchmode -nographics \
  -projectPath "/path/to/AR-Handyman" \
  -buildTarget Android \
  -executeMethod ARHandyman.Build.BuildCommand.BuildQuestAPK
```

### Шаг 8. Установка на Quest 3

```bash
# Через ADB (USB или Wi-Fi)
adb install -r build/Android/AR-Handyman.apk

# Или перетащите APK в Meta Quest Developer Hub
```

---

## Настройка CI/CD (GitHub Actions)

Автоматическая сборка APK при каждом пуше в `main`:

### Предварительная настройка

1. Получите Unity License (Personal или Pro)
2. Добавьте секрет в GitHub:
   ```
   Settings → Secrets and variables → Actions → New repository secret
   Name: UNITY_LICENSE
   Value: <содержимое файла .ulf>
   ```

### Как работает workflow

Файл `.github/workflows/build-quest3.yml`:

1. **Триггер**: push в `main`/`develop` или ручной запуск (workflow_dispatch)
2. **Unity Builder** (game-ci/unity-builder@v4) собирает APK для Android
3. **Артефакт**: `AR-Handyman-Quest3.apk` доступен для скачивания 14 дней

```yaml
# Файл уже включён в проект — .github/workflows/build-quest3.yml
# Достаточно добавить секрет UNITY_LICENSE в настройках репозитория
```

---

## Описание скриптов

### `SpatialAnchorManager.cs` (Core)

Управляет жизненным циклом пространственных якорей Meta Spatial Anchors.

| Метод | Описание |
|-------|----------|
| `CreateAnchorAsync(pos, rot)` | Создаёт якорь в точке на поверхности |
| `DeleteAnchorAsync(uuid)` | Удаляет якорь по UUID |
| `SaveAllAnchorsAsync()` | Сохраняет все якоря в облако Meta |
| `LoadAnchorsAsync(uuids)` | Загружает якоря из облака |
| `ClearLocalAnchors()` | Очищает локальный кэш |

Лимит: **50 якорей** одновременно. Автосохранение каждые 30 сек.

### `LaserLevelController.cs` (Tools)

Виртуальный лазерный уровень с тремя осями.

| Метод | Описание |
|-------|----------|
| `SetAnchorPoint(pos, normal)` | Размещает уровень на поверхности |
| `ToggleAxisX/Y/Z()` | Переключает отображение осей |
| `SetLaserLength(float)` | Устанавливает длину лучей |
| `SetAllLasersActive(bool)` | Вкл/Выкл все лазеры |

Использует ортонормальный базис из нормали поверхности для корректной проекции.

### `GridRenderer.cs` (Tools)

Процедурная сетка плитки — единый Mesh (single draw call).

| Метод | Описание |
|-------|----------|
| `SetTileSize(w, h)` | Размер одной плитки (м) |
| `SetGroutWidth(w)` | Ширина шва (м) |
| `SetGridSize(cols, rows)` | Размер сетки |
| `RebuildMesh()` | Пересобирает процедурный Mesh |

Максимум: **50x50** ячеек.

### `MicroSaaSEntitlementCheck.cs` (Services)

Серверная проверка подписки через Meta Platform Billing API.

| Метод | Описание |
|-------|----------|
| `CheckEntitlementAsync()` | Асинхронная проверка права доступа |
| `IsSubscribed` | Текущий статус подписки (bool) |
| `LastError` | Последняя ошибка (string) |

События: `OnSubscriptionStatusChanged`, `OnEntitlementError`, `OnCheckCompleted`.

---

## Схема архитектуры

```
┌─────────────────────────────────────────────────┐
│                  AR-Handyman                     │
├─────────────────────────────────────────────────┤
│  Слой UX / Взаимодействие                        │
│  ┌──────────┐ ┌──────────┐ ┌──────────────┐     │
│  │ XR Ray   │ │ Hand     │ │ Menu         │     │
│  │ Interact.│ │ Tracking │ │ Controller   │     │
│  └────┬─────┘ └────┬─────┘ └──────┬───────┘     │
│       └─────────────┼──────────────┘              │
│              Событийная шина (Events)              │
├─────────────────────┼───────────────────────────┤
│  Слой Инструментов   │                           │
│  ┌──────────┐ ┌──────┴────┐ ┌──────────────┐    │
│  │ Laser    │ │ Grid      │ │ Spatial      │    │
│  │ Level    │ │ Renderer  │ │ Ruler        │    │
│  └──────────┘ └───────────┘ └──────────────┘    │
├─────────────────────────────────────────────────┤
│  Слой Пространственных Сервисов                   │
│  ┌──────────────┐ ┌───────────────┐              │
│  │ Spatial      │ │ Micro-SaaS    │              │
│  │ Anchor Mgr   │ │ Billing       │              │
│  └──────────────┘ └───────────────┘              │
├─────────────────────────────────────────────────┤
│  Платформа: OpenXR + Meta XR SDK + URP           │
└─────────────────────────────────────────────────┘
```

---

## Рекомендации по оптимизации

| Параметр | Значение | Причина |
|----------|----------|---------|
| Рендеринг | URP Forward+ | Оптимально для MR на Quest 3 |
| Антиалиасинг | FXAA (не MSAA) | Меньшая нагрузка на GPU |
| Текстуры | ASTC 6x6 | Оптимальный баланс качества/размера |
| Target FPS | 90 Hz | Стандарт Quest 3 |
| Draw Calls | Минимизация (SRP Batcher) | Стабильный фреймрейт |
| Меш-сетка | Single mesh (GridRenderer) | Один draw call вместо N^2 |
| Лазеры | LineRenderer (Unlit) | Минимальный шейдерный overhead |

---

## Лицензия

Этот проект предоставляется как исходный код для образовательных целей.
При коммерческом использовании убедитесь, что у вас есть:
- Активная лицензия Unity (Personal или Pro)
- Аккаунт Meta Developer с подтверждённым приложением
- Соблюдение политик Meta Platform (App Lab / Oculus Store)

---

## Полезные ссылки

- [Unity 2023 LTS Download](https://unity.com/releases/lts)
- [Meta XR SDK Documentation](https://developer.meta.com/resources/meta-xr-sdk/)
- [OpenXR Plugin for Unity](https://docs.unity3d.com/Packages/com.unity.xr.openxr@latest)
- [XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@latest)
- [Meta Quest Developer Hub](https://developer.meta.com/tools/quest-developer-hub/)
- [Meta IAP Documentation](https://developer.meta.com/resources/in-app-purchasing/)
- [game-ci Unity Builder](https://game.ci/docs/github/unity-builder)