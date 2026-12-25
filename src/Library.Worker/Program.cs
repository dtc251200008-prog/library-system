using Library.Shared;
using Library.Worker;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<ReservationProcessor>();
builder.Services.AddHostedService<ReservationConsumer>();

builder.Build().Run();
