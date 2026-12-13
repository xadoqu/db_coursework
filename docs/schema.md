# Схема бази даних та нормалізація

## ER-діаграма

```mermaid
erDiagram
    CLUBS ||--o{ CONTRACTS : "укладає"
    PLAYERS ||--o{ CONTRACTS : "має"
    PLAYERS ||--o{ TRANSFERS : "переходить"
    CLUBS ||--o{ TRANSFERS : "продає (SET NULL)"
    CLUBS ||--o{ TRANSFERS : "купує (RESTRICT)"
    CLUBS ||--o{ MATCHES : "приймає_вдома"
    CLUBS ||--o{ MATCHES : "грає_на_виїзді"
    MATCHES ||--o{ PLAYER_MATCH_STATS : "містить (CASCADE)"
    PLAYERS ||--o{ PLAYER_MATCH_STATS : "набирає"
    PLAYERS ||--o{ SCOUTING_REPORTS : "оцінюється (CASCADE)"

    CLUBS {
        int club_id PK
        varchar name UK
        varchar country
        decimal budget
        decimal wage_cap
        int version
        timestamp created_at
    }

    PLAYERS {
        int player_id PK
        varchar full_name
        date birth_date
        varchar position
        decimal market_value
        boolean is_retired
        timestamp deleted_at
    }

    CONTRACTS {
        int contract_id PK
        int player_id FK
        int club_id FK
        decimal weekly_wage
        date start_date
        date end_date
        boolean is_active
    }

    TRANSFERS {
        int transfer_id PK
        int player_id FK
        int from_club_id FK
        int to_club_id FK
        decimal transfer_fee
        date transfer_date
        varchar status
    }

    MATCHES {
        int match_id PK
        int home_club_id FK
        int away_club_id FK
        int home_goals
        int away_goals
        date match_date
    }

    PLAYER_MATCH_STATS {
        int stat_id PK
        int match_id FK
        int player_id FK
        int minutes_played
        int goals
        int assists
        decimal rating
    }

    SCOUTING_REPORTS {
        int report_id PK
        int player_id FK
        varchar scout_name
        int potential_rating
        text notes
        varchar status
        timestamp created_at
    }
```

# Таблиці та обмеження цілісності

* clubs містить назву клубу, країну, трансферний бюджет, тижневий ліміт зарплат та лічильник version для перевірки одночасного оновлення.

* players зберігає ім'я гравця, дату народження, позицію, ринкову вартість, прапорець is_retired та час видалення deleted_at.

* contracts зв'язує гравців і клуби. Обмеження weekly_wage > 0 та end_date > start_date відсікають некоректні договори, а частковий унікальний індекс idx_unique_active_contract_per_player не дає створити два активних контракти для одного гравця.

* transfers зберігає історію переходів. Умова from_club_id IS DISTINCT FROM to_club_id забороняє трансфер гравця в його поточний клуб, а поле status приймає значення pending, completed або cancelled.

* matches фіксує матчі між клубами з перевіркою home_club_id <> away_club_id, щоб клуб не міг зіграти сам із собою.

* player_match_stats зберігає статистику гравців у кожному матчі. Унікальний ключ UNIQUE не дозволяє двічі записати одного гравця на той самий матч. Перевірки обмежують хвилини на полі та оцінку.

* scouting_reports містить нотатки скаутів, оцінку потенціалу та статус розгляду звіту.

# Правила видалення для зовнішніх ключів

* ON DELETE RESTRICT стоїть на зв'язках у таблицях contracts, transfers та matches. Це не дає випадково видалити клуб чи гравця, якщо по них є контракти, угоди або зіграні матчі.

* ON DELETE CASCADE використано для player_match_stats.match_id та scouting_reports.player_id. Якщо видаляється матч, статистика гравців за цей матч видаляється разом із ним.

* ON DELETE SET NULL стоїть на transfers.from_club_id. Якщо клуб-продавець перестане існувати або гравець переходив як вільний агент, сам запис про трансфер залишиться в базі.

# Відповідність 3-й нормальній формі

* У всіх таблицях є первинний ключ, а в комірках зберігаються тільки прості значення без масивів чи списків.

* Усі первинні ключі складаються з одного стовпця, тому неключові поля залежать від ключа повністю.

* Неключові поля не залежать одне від одного. Наприклад, бюджет і країна клубу лежать тільки в clubs, а в contracts і transfers ми не дублюємо ці дані, а посилаємося на клуб через club_id.

# Індекси

* idx_players_position_value ON players прискорює фільтрацію гравців за позицією та сортування за ціною.

* idx_contracts_active_club ON contracts допомагає швидко вибрати активний склад клубу та порахувати суму зарплат SUM.

* idx_match_stats_player ON player_match_stats прискорює підрахунок середньої оцінки гравців за сезон.
