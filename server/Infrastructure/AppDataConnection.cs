using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Data;

namespace Infrastructure;

public class AppDataConnection(DataOptions<AppDataConnection> options)
    : DataConnection(options.Options)
{
    public ITable<User> Users => this.GetTable<User>();
    public ITable<HolidayRequest> HolidayRequests => this.GetTable<HolidayRequest>();
    public ITable<PublicHoliday> PublicHolidays => this.GetTable<PublicHoliday>();
    public ITable<WorkSchedule> WorkSchedules => this.GetTable<WorkSchedule>();
    public ITable<HolidayRule> HolidayRules => this.GetTable<HolidayRule>();
    public ITable<CancellationRequest> CancellationRequests => this.GetTable<CancellationRequest>();
    public ITable<TransferRequest> TransferRequests => this.GetTable<TransferRequest>();
}