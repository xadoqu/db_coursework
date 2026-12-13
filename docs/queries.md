# Опис SQL-запитів, транзакцій та тестування

## Робота з транзакціями

### Проведення трансферу
Операція купівлі гравця виконується в одній транзакції PostgreSQL:
1. Перевіряємо, чи не завершив гравець кар'єру, чи вистачає грошей у покупця і чи не перевищить нова зарплата ліміт клубу.
2. Закриваємо поточний контракт гравця.
3. Додаємо запис у transfers з конструкцією RETURNING, щоб одразу отримати створений рядок без зайвого SELECT.
4. Створюємо новий активний контракт у новому клубі.
5. Знімаємо суму трансферу з бюджету покупця і додаємо її продавцю.

Якщо на будь-якому етапі виникає помилка або спрацьовує перевірка CHECK, у блоці catch викликається tx.Rollback(), і база скасовує всі попередні зміни.

### Запис матчу зі статистикою
У межах однієї транзакції створюється запис у matches, після чого в циклі додаються рядки в player_match_stats для кожного гравця. Якщо дані хоча б одного гравця некоректні, транзакція відкочується, щоб у базі не залишався матч без статистики.

## Блокування та способи видалення даних

### Оптимістичне блокування
Щоб два менеджери одного клубу не могли одночасно підняти зарплату двом гравцям і сумарно вийти за межі wage_cap, у таблиці clubs використовується колонка version:
```
UPDATE clubs
SET version = version + 1
WHERE club_id = @ClubId AND version = @expectedClubVersion;
```
Якщо інший потік уже встиг змінити дані клубу, запит оновить 0 рядків, метод викине InvalidOperationException і скасує зміну зарплати.

# Hard Delete та Soft Delete

* Фізичне видалення: команда DELETE FROM transfers видаляє тільки чернетки трансферів зі статусом pending. Вже проведені трансфери (completed) видаляти заборонено.

* М'яке видалення: при завершенні кар'єри рядок гравця не видаляється з players, а отримує is_retired = TRUE та deleted_at = NOW(). Активний контракт закривається, але історія матчів у player_match_stats залишається цілою.

# Аналітичні запити

* Топ-3 найдорожчих гравців на кожній позиції
```
WITH ranked_players AS (
    SELECT 
        player_id AS PlayerId,
        full_name AS FullName,
        position AS Position,
        market_value AS MarketValue,
        ROW_NUMBER() OVER (PARTITION BY position ORDER BY market_value DESC) AS RankInPosition,
        ROUND(
            (market_value * 100.0) / NULLIF(SUM(market_value) OVER (PARTITION BY position), 0),
            2
        ) AS ShareOfPositionValuePercent
    FROM players
    WHERE is_retired = FALSE
)
SELECT PlayerId, FullName, Position, MarketValue, RankInPosition, ShareOfPositionValuePercent
FROM ranked_players
WHERE RankInPosition <= 3
ORDER BY Position, RankInPosition;
```
У SQL фільтр WHERE спрацьовує до обчислення віконних функцій, тому запит розбитий на два етапи. Спочатку всередині CTE ranked_players функція ROW_NUMBER() нумерує гравців усередині кожної позиції, а SUM() OVER (PARTITION BY position) рахує загальну вартість усіх гравців цієї позиції. Потім зовнішній SELECT залишає тільки перших трьох гравців.

* Статистика гравців за сезон
```
SELECT 
    p.player_id AS PlayerId,
    p.full_name AS FullName,
    p.position AS Position,
    COALESCE(cl.name, 'Free Agent') AS CurrentClub,
    COUNT(pms.stat_id) AS MatchesPlayed,
    SUM(pms.goals + pms.assists) AS TotalGoalContributions,
    ROUND(AVG(pms.rating), 2) AS AverageRating,
    CASE 
        WHEN AVG(pms.rating) >= 8.5 THEN 'World Class'
        WHEN AVG(pms.rating) >= 7.7 THEN 'Key Player'
        ELSE 'Rotation'
    END AS PerformanceTier
FROM players p
JOIN player_match_stats pms ON p.player_id = pms.player_id
LEFT JOIN contracts c ON p.player_id = c.player_id AND c.is_active = TRUE
LEFT JOIN clubs cl ON c.club_id = cl.club_id
WHERE p.is_retired = FALSE
GROUP BY p.player_id, p.full_name, p.position, cl.name
HAVING COUNT(pms.stat_id) >= @minMatches
ORDER BY AverageRating DESC, TotalGoalContributions DESC;
```

Запит з'єднує 4 таблиці. Використовується LEFT JOIN, щоб вільні агенти без активного контракту не губилися з вибірки. Фільтр WHERE відсікає гравців, які завершили кар'єру, до групування, а HAVING фільтрує вже згруповані результати за мінімальною кількістю матчів. Конструкція CASE ділить гравців на три категорії за середнім рейтингом.

# Захист від SQL-ін'єкцій та тестування
* Усі запити через Dapper використовують параметри (@playerId, @pattern тощо) замість склеювання рядків, тому драйвер Npgsql передає значення окремо від тексту команди.

* Для перевірки логіки написано 10 інтеграційних тестів на xUnit. Вони запускаються проти реального контейнера PostgreSQL 16 і перевіряють обмеження CHECK, зовнішні ключі та відкат транзакцій. Після виконання кожен тест повертає змінені рядки у початковий стан або видаляє тимчасові тестові записи.
