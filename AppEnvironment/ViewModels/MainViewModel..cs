using AppEnvironment.Models;
using AppEnvironment.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Configuration;
using System.Collections.ObjectModel;
using System.IO;

namespace AppEnvironment.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly EnvironmentService _envService;
    private readonly LoggingService _loggingService;
    private readonly IConfiguration _config;

    [ObservableProperty]
    public ObservableCollection<EnvVariable> variables;

    public MainViewModel()
    {
        _config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        _envService = new EnvironmentService();
        _loggingService = new LoggingService(_config);

        var defaultVars = _config.GetSection("EnvironmentVariables").Get<List<EnvVariable>>() ?? new List<EnvVariable>();

        Variables = new ObservableCollection<EnvVariable>(_envService.LoadVariables(defaultVars));
    }

    [RelayCommand]
    private void AddVariable()
    {
        var newVar = new EnvVariable { Name = "NewVar", Value = "", Comment = "" };
        Variables.Add(newVar);
    }

    [RelayCommand]
    private void RemoveVariable(EnvVariable variable)
    {
        if (variable == null) return;
        Variables.Remove(variable);
        _envService.DeleteVariable(variable.Name);
        _loggingService.LogChange($"Удалена переменная: {variable.Name}");
    }

    [RelayCommand]
    private void SaveAll()
    {
        _envService.SaveAll(Variables);
        _loggingService.LogChange("Все переменные сохранены");
    }
}
