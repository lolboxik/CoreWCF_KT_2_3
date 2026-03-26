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
