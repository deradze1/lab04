# Desk · Лабораторная работа № 4
Рефакторинг [Desk из работы № 2](https://github.com/deradze1/lab02/tree/main/Desk). Сохранены сущности, SQLite, репозитории и UnitOfWork. TicketService вынесен из Repository.cs и принимает IUnitOfWork. Сценарий Program.cs перенесён в AsyncCycle с проверками xUnit. Библиотека Desk и тесты собираются отдельно.

## Проверка
Из корня с .NET SDK 8, Python 3 и доступом к NuGet выполните команды в чистом каталоге результатов.

```sh
dotnet build Tests -c Release
dotnet test Tests -c Release --no-build --filter Stage=Baseline --collect:"XPlat Code Coverage" --results-directory before
dotnet test Tests -c Release --no-build --collect:"XPlat Code Coverage" --results-directory after --logger "trx;LogFileName=run.trx"
python report.py
python report.py --check
```

Первый замер выполняет один успешный сценарий, второй — все тесты того же кода. Moq изолирует сервис. Два интеграционных теста используют SQLite в памяти. Покрытие измеряется для всей библиотеки Desk. В Actions публикуются отчёты Coverlet и длительности тестов. При наличии Chrome скрипт делает снимки HTML-отчётов.
