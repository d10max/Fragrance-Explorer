# Backlog & Notes for Future Iterations (Post-MVP)

Цей файл фіксує відомі архітектурні особливості, технічний борг та ідеї покращень, які свідомо відкладені на етап після завершення поточного MVP.

---

## 1. Окреме сімейство `Amber` (`Amber & Floral`) у каталозі vs модель у БД

* **Контекст:**
  * На фронтенді в `PerfumeCatalogPage.tsx` серед швидких фільтрів за сімейством є 5 категорій: `Woody`, `Citrus`, `Fresh`, `Spicy` та **`Amber` (`Amber & Floral`)**.
  * Водночас під час парсингу й сідингу датасету (`PerfumeMapper.cs` + `family_mapping.json`) усі парфуми у таблиці `Perfumes` отримують лише **4 канонічні значення `Family`**: `Woody`, `Spicy`, `Fresh`, `Citrus` (акорди `amber`, `vanilla`, `balsamic`, `sweet` мапляться в `Spicy`, а `floral` — у `Fresh`).
* **Як працює в MVP:**
  * Бекенд працює напряму з наявною колонкою `Perfumes.Family` (`Woody`, `Citrus`, `Fresh`, `Spicy`) без зміни схеми сідингу чи віртуальних фільтрів.
* **Що зробити в майбутньому (обрати один із варіантів):**
  1. **Віртуальний фільтр на рівні DAL:** у `PerfumeRepository` для запиту `Family == "Amber"` та у `GetFamilyCountsAsync` визначати групу `Amber` через наявність домінантних акордів (`amber`, `vanilla`, `balsamic`, `resins`, `sweet`) у `PerfumeAccords`; **або**
  2. **Розширення `family_mapping.json` + пересід (`--reseed`):** виділити `Amber` (та за потреби `Floral`) у повноцінні канонічні сімейства в `PerfumeMapper` і оновити чіпи на `PerfumeHousePage` та осі Radar Chart на `PerfumeComparePage`; **або**
  3. **Синхронізація UI до 4 сімейств:** залишити на `PerfumeCatalogPage` ті самі 4 сімейства (`Woody`, `Citrus`, `Fresh & Floral`, `Spicy & Warm`), що вже використовуються на `PerfumeHousePage` і в `family_mapping.json`.

---

## 2. Інтеграція Frontend ↔ Backend

* Підключити `PerfumeCatalogPage`, `PerfumeDetailPage`, `PerfumeHousePage`, `PerfumeComparePage` та `CompareTray` до ендпоінтів Енциклопедії та Порівняння, замінивши статичні моки `perfumes.data.ts` і `houses.data.ts`.
* Використовувати композитний ідентифікатор `"{id}-{slug}"` (або числовий `id`) у посиланнях карток каталогу, переходів із Finder та слотах `CompareTray`, щоб фланкери й однойменні аромати різних брендів завжди відкривалися детерміновано.
* На сторінці `PerfumeComparePage` підключити вибір аромату (`Change scent ↻`) до вже реалізованого автокомпліт-ендпоінта `GET /api/perfumes/search?query=...` замість рендеру повного списку каталогу в дропдауні.

---

## 3. Профіль користувача та авторизація (`FEATURES.ENABLE_PROFILE`)

* Наразі на фронтенді фіча-флаг `ENABLE_PROFILE = false` (`src/const/common.ts`) вимикає профіль і модалку авторизації для MVP.
* Для повноцінного запуску профілю потрібно реалізувати бекенд:
  * таблиці `Users`, `UserFavoritePerfumes` (Wardrobe), `UserSearchHistory`;
  * JWT-аутентифікацію (реєстрація, логін, зміна пароля);
  * розрахунок персонального `% Match with your profile` та даних для діаграми `ScentTasteChart`.

---

## 4. Оптимізація пошуку в БД

* Розглянути додавання `pg_trgm` (GIN-індексів у PostgreSQL) для ще швидшого підрядкового пошуку (`ILike '%...%'`) по назвах парфумів і нот у каталозі при подальшому зростанні бази даних.
