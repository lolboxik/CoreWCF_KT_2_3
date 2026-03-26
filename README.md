# Bank Service на CoreWCF

## Структура проекта

```
CoreWCF_2/
├── SecureBankService/     # WCF-сервис с API
│   ├── Contracts/         # Контракты данных и сервисов
│   ├── Models/            # Модели Identity и EF Core
│   ├── Services/          # Реализация BankService
│   ├── Controllers/       # REST API контроллеры
│   ├── Behaviors/         # Кастомные поведения WCF
│   └── Program.cs         # Точка входа и конфигурация
└── HttpClient/            # Консольный клиент
    └── Program.cs         # Интерактивный клиент
```

## Контракты данных

### BankAccount
- AccountNumber - номер счета
- Balance - баланс
- Currency - валюта
- IsBlocked - статус блокировки

### Transaction
- Id - идентификатор транзакции
- FromAccount - счет отправителя
- ToAccount - счет получателя
- Amount - сумма
- Timestamp - дата и время
- Description - описание

### AuthToken
- Token - JWT токен
- Expires - срок действия
- Roles - роли пользователя

## Роли и права доступа

### Client
- Просмотр своего счета
- Просмотр своих транзакций
- Обновление токена

### Operator
- Все права Client
- Просмотр всех счетов клиентов

### Administrator
- Все права Operator
- Блокировка/разблокировка счетов
- Полный доступ ко всем операциям

## Запуск проекта

### 1. Запуск сервиса

```bash
cd SecureBankService
dotnet run
```

Сервис запускается на https://localhost:5001

### 2. Запуск клиента

```bash
cd HttpClient
dotnet run
```

## Тестовые пользователи

| Логин | Пароль | Роль |
|-------|--------|------|
| client_user | Password123! | Client |
| operator_user | Password123! | Operator |
| admin_user | Password123! | Administrator |

Фото с примерами работы сервиса:
<img width="1115" height="1031" alt="1" src="https://github.com/user-attachments/assets/f8f42092-515b-4e13-be35-a77e82d2a053" />
<img width="1113" height="1027" alt="2" src="https://github.com/user-attachments/assets/365c56b8-0278-4f48-976b-3daff791ed88" />
<img width="1096" height="547" alt="3" src="https://github.com/user-attachments/assets/f8cd15dd-954d-40ec-ac1c-5a9dcfbf4766" />
<img width="1435" height="372" alt="Swagger2" src="https://github.com/user-attachments/assets/04cb305f-2716-4a46-b5f0-960793a81579" />
<img width="1493" height="664" alt="Swagger" src="https://github.com/user-attachments/assets/9f2bc0b2-6365-449c-addb-14bbed5579ea" />
