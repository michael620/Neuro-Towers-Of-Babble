using System;
using System.Collections.Generic;
using System.Linq;
using NeuroSdk.Actions;
using NeuroSdk.Json;
using NeuroSdk.Websocket;
using Newtonsoft.Json.Linq;
using NeuroTowersOfBabble.Core.Flow;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Neuro;

/// <summary>Exposes one Core <see cref="ActionSpec"/> to Neuro; all decisions stay in the FlowController.</summary>
public sealed class SpecAction : NeuroAction<GameCommand>
{
    private readonly ActionSpec _spec;
    private readonly FlowController _flow;
    private readonly NeuroLog _log;

    public SpecAction(ActionSpec spec, FlowController flow, NeuroLog log)
    {
        _spec = spec;
        _flow = flow;
        _log = log;
    }

    public override string Name => _spec.Name;
    protected override string Description => _spec.Description;

    protected override JsonSchema? Schema => _spec.Params.Count == 0
        ? null
        : QJS.WrapObject(_spec.Params.ToDictionary(
            p => p.Name,
            p => p.Kind == ParamKind.Choice ? QJS.Enum(p.Choices) : QJS.Type(JsonSchemaType.String)));

    protected override ExecutionResult Validate(ActionJData actionData, out GameCommand? parsedData)
    {
        parsedData = null;
        try
        {
            var args = new Dictionary<string, string?>();
            foreach (var p in _spec.Params)
                args[p.Name] = ReadString(actionData.Data, p.Name);

            var v = _flow.Validate(Name, args);
            parsedData = v.Command;
            return v.Command != null ? ExecutionResult.Success() : ExecutionResult.Failure(v.Error!);
        }
        catch (Exception e)
        {
            _log.Error($"[action] {Name} validation threw: {e}");
            return ExecutionResult.ModFailure($"Validating {Name} failed: {e.Message}");
        }
    }

    protected override void Execute(GameCommand? parsedData)
    {
        if (parsedData == null) return;
        try
        {
            _flow.Execute(parsedData);
        }
        catch (Exception e)
        {
            _log.Error($"[action] {Name} execution threw: {e}");
        }
    }

    private static string? ReadString(JToken? data, string name)
    {
        if (data is not JObject obj || !obj.TryGetValue(name, out var token)) return null;
        return token.Type == JTokenType.Null ? null : token.ToString();
    }
}
