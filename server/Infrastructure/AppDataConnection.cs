using LinqToDB;
using LinqToDB.Data;

namespace Infrastructure;

public class AppDataConnection(DataOptions<AppDataConnection> options)
    : DataConnection(options.Options)
{
    // Tables will be added here later, e.g.:
    // public ITable<Employee> Employees => this.GetTable<Employee>();
}