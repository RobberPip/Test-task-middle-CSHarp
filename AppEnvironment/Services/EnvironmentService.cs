using AppEnvironment.Models;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AppEnvironment.Services;

public class EnvironmentService
{
    private const string CommentsFile = "comments.json";

    public List<EnvVariable> LoadVariables(IEnumerable<EnvVariable> defaultVars)
    {
        var comments = LoadComments();
        var envVariables = new Dictionary<string, EnvVariable>();

        var allUserVars = Environment.GetEnvironmentVariables(EnvironmentVariableTarget.User);
        foreach (var key in allUserVars.Keys)
        {
            var name = key.ToString()!;
            envVariables[name] = new EnvVariable
            {
                Name = name,
                Value = allUserVars[key]?.ToString() ?? "",
                Comment = comments.GetValueOrDefault(name, "")
            };
        }
        foreach (var defVar in defaultVars)
        {
            if (!envVariables.ContainsKey(defVar.Name))
            {
                Environment.SetEnvironmentVariable(defVar.Name, defVar.Value, EnvironmentVariableTarget.User);

                envVariables[defVar.Name] = new EnvVariable
                {
                    Name = defVar.Name,
                    Value = defVar.Value,
                    Comment = defVar.Comment ?? ""
                };

                comments[defVar.Name] = defVar.Comment ?? "";
            }
        }

        SaveComments(comments);
        return envVariables.Values.ToList();
    }

    public void SaveAll(IEnumerable<EnvVariable> variables)
    {
        var comments = LoadComments();

        foreach (var variable in variables)
        {
            if (string.IsNullOrWhiteSpace(variable.Name)) continue;

            Environment.SetEnvironmentVariable(variable.Name, variable.Value, EnvironmentVariableTarget.User);
            comments[variable.Name] = variable.Comment ?? "";
        }

        SaveComments(comments);
    }

    public void DeleteVariable(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;

        Environment.SetEnvironmentVariable(name, null, EnvironmentVariableTarget.User);

        var comments = LoadComments();
        if (comments.ContainsKey(name))
            comments.Remove(name);
        SaveComments(comments);
    }
    /// <summary>
    /// Данный метод отвечает за логику хранения комментарив переменных окружения
    /// Т.к. стандартные средства Windows этого не поддерживают
    /// </summary>
    private Dictionary<string, string> LoadComments()
    {
        if (!File.Exists(CommentsFile)) return new Dictionary<string, string>();
        var json = File.ReadAllText(CommentsFile);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
    }

    private void SaveComments(Dictionary<string, string> comments)
    {
        var json = JsonSerializer.Serialize(comments, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(CommentsFile, json);
    }
}
