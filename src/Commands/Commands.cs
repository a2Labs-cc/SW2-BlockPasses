using System;
using System.Threading.Tasks;

using SwiftlyS2.Shared.Commands;
using SwiftlyS2.Shared.Menu;
using SwiftlyS2.Shared.Menu.Components;
using SwiftlyS2.Shared.Players;

namespace BlockPasses;

public partial class BlockPasses
{
    private IMenu BuildAddPresetMenu(SwiftlyS2.Shared.ISwiftlyCore core, IPlayer player)
    {
        var builder = core.Menu.CreateMenu("blockpasses.presets")
            .WithTitle("Add block");

        if (_config.ModelPresets.Count == 0)
        {
            builder.Add(new ButtonComponent("(no presets configured)"));
            return builder.Build();
        }

        foreach (var preset in _config.ModelPresets)
        {
            if (preset is null) continue;
            if (string.IsNullOrWhiteSpace(preset.ModelPath)) continue;
            var modelPath = preset.ModelPath;
            var label = string.IsNullOrWhiteSpace(preset.Name) ? modelPath : preset.Name;
            var opt = new ButtonComponent(label);
            opt.OnSelect = async args =>
            {
                core.Scheduler.NextTick(() =>
                {
                    _editorService?.AddBlockAtAim(args.Player, modelPath);
                });
                await ValueTask.CompletedTask;
            };
            builder.Add(opt);
        }

        return builder.Build();
    }

    public void OnCmdMenu(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        var core = Core;
        BuildBlockPassMenu(core, context.Sender).Open(context.Sender);
    }

    private IMenu BuildBlockPassMenu(SwiftlyS2.Shared.ISwiftlyCore core, IPlayer player)
    {
        var builder = core.Menu.CreateMenu("blockpasses.editor")
            .WithTitle("BlockPasses Editor");

        var editModeEnabled = _editorService is not null && _editorService.IsInEditMode(player);
        var editLabel = editModeEnabled ? "Edit mode: ON" : "Edit mode: OFF";

        var toggleEdit = new ButtonComponent(editLabel);
        toggleEdit.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                if (_editorService is null) return;
                if (_editorService.IsInEditMode(args.Player))
                {
                    _editorService.DisableEditMode(args.Player);
                    core.Engine.ExecuteCommand("mp_warmup_pausetimer 0");
                    core.Engine.ExecuteCommand("mp_warmup_end");
                }
                else
                {
                    _editorService.EnableEditMode(args.Player);
                    core.Engine.ExecuteCommand("mp_warmup_pausetimer 1");
                    core.Engine.ExecuteCommand("mp_warmuptime 999999");
                    core.Engine.ExecuteCommand("mp_warmup_start");
                }

                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(toggleEdit);

        var add = new ButtonComponent("Add block at aim");
        add.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.AddBlockAtAim(args.Player);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(add);

        var remove = new ButtonComponent("Remove block at aim");
        remove.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.RemoveBlockAtAim(args.Player);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(remove);

        if (editModeEnabled)
        {
            var spawnAll = new ButtonComponent("Spawn all blocks");
            spawnAll.OnSelect = async args =>
            {
                core.Scheduler.NextTick(() =>
                {
                    SpawnAllBlocks(args.Player);
                    BuildBlockPassMenu(core, args.Player).Open(args.Player);
                });
                await ValueTask.CompletedTask;
            };
            builder.Add(spawnAll);
        }

        const float moveStep = 5f;
        var up = new ButtonComponent($"Move up (+{moveStep})");
        up.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.MoveBlockAtAim(args.Player, +moveStep);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(up);

        var down = new ButtonComponent($"Move down (-{moveStep})");
        down.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.MoveBlockAtAim(args.Player, -moveStep);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(down);

        const float rotStep = 15f;
        var rotLeft = new ButtonComponent($"Rotate -{rotStep}");
        rotLeft.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.RotateBlockAtAim(args.Player, -rotStep);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(rotLeft);

        var rotRight = new ButtonComponent($"Rotate +{rotStep}");
        rotRight.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.RotateBlockAtAim(args.Player, +rotStep);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(rotRight);

        const float scaleStep = 0.1f;
        var scalePlus = new ButtonComponent($"Scale +{scaleStep}");
        scalePlus.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.ScaleBlockAtAim(args.Player, +scaleStep);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(scalePlus);

        var scaleMinus = new ButtonComponent($"Scale -{scaleStep}");
        scaleMinus.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.ScaleBlockAtAim(args.Player, -scaleStep);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(scaleMinus);

        var save = new ButtonComponent("Save blocks");
        save.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _editorService?.Save(args.Player);
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(save);

        var reload = new ButtonComponent("Reload config");
        reload.OnSelect = async args =>
        {
            core.Scheduler.NextTick(() =>
            {
                _config = _configService?.LoadConfig() ?? _config;
                _precachingService?.UpdateConfig(_config);
                try
                {
                    var mapName = core.Engine.GlobalVars.MapName.Value;
                    var blocks = _mapDataService?.Reload(mapName) ?? new BlockPassMapDataService(core, core.Logger).Load(mapName);
                    _precachingService?.UpdateMapBlocks(blocks);
                }
                catch
                {
                }
                BuildBlockPassMenu(core, args.Player).Open(args.Player);
            });
            await ValueTask.CompletedTask;
        };
        builder.Add(reload);

        return builder.Build();
    }

    [Command("bp_edit", registerRaw: true, permission: "blockpasses.edit")]
    public void OnCmdEdit(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        var arg = context.Args.Length > 0 ? (context.Args[0] ?? string.Empty).Trim() : string.Empty;
        var enable = !(arg == "0" || arg.Equals("off", StringComparison.OrdinalIgnoreCase) || arg.Equals("false", StringComparison.OrdinalIgnoreCase));

        if (enable)
        {
            _editorService.EnableEditMode(context.Sender);
            Core.Engine.ExecuteCommand("mp_warmup_pausetimer 1");
            Core.Engine.ExecuteCommand("mp_warmuptime 999999");
            Core.Engine.ExecuteCommand("mp_warmup_start");
        }
        else
        {
            _editorService.DisableEditMode(context.Sender);
            Core.Engine.ExecuteCommand("mp_warmup_pausetimer 0");
            Core.Engine.ExecuteCommand("mp_warmup_end");
        }

        UpdateEditorCommandRegistration();
    }

    public void OnCmdAdd(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        var modelPath = context.Args.Length > 0 ? context.Args[0] : null;
        if (!string.IsNullOrWhiteSpace(modelPath))
        {
            _editorService.AddBlockAtAim(context.Sender, modelPath);
            return;
        }

        var core = Core;
        BuildAddPresetMenu(core, context.Sender).Open(context.Sender);
    }

    public void OnCmdRemove(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        _editorService.RemoveBlockAtAim(context.Sender);
    }

    public void OnCmdRotate(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        var degrees = 15f;
        if (context.Args.Length > 0 && float.TryParse(context.Args[0], out var parsed)) degrees = parsed;
        _editorService.RotateBlockAtAim(context.Sender, degrees);
    }

    public void OnCmdScale(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        var delta = 0.1f;
        if (context.Args.Length > 0 && float.TryParse(context.Args[0], out var parsed)) delta = parsed;
        _editorService.ScaleBlockAtAim(context.Sender, delta);
    }

    public void OnCmdUp(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        var step = 5f;
        if (context.Args.Length > 0 && float.TryParse(context.Args[0], out var parsed)) step = parsed;
        _editorService.MoveBlockAtAim(context.Sender, Math.Abs(step));
    }

    public void OnCmdDown(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        if (_editorService is null)
        {
            SendChat(context.Sender, "BlockPasses editor not ready.");
            return;
        }

        var step = 5f;
        if (context.Args.Length > 0 && float.TryParse(context.Args[0], out var parsed)) step = parsed;
        _editorService.MoveBlockAtAim(context.Sender, -Math.Abs(step));
    }

    public void OnCmdSpawnAll(ICommandContext context)
    {
        if (!context.IsSentByPlayer || context.Sender is null)
        {
            context.Reply("This command can only be used by a player.");
            return;
        }

        SpawnAllBlocks(context.Sender);
    }

    private void SpawnAllBlocks(IPlayer player)
    {
        if (player is null || !player.IsValid) return;

        if (_editorService is null || _mapDataService is null || _entityManager is null)
        {
            SendChat(player, "BlockPasses editor not ready.");
            return;
        }

        if (!_editorService.IsInEditMode(player))
        {
            SendChat(player, "You must be in edit mode to spawn blocks.");
            return;
        }

        var mapName = Core.Engine.GlobalVars.MapName.Value;
        if (string.IsNullOrWhiteSpace(mapName)) return;

        var blocks = _mapDataService.GetBlocks(mapName);
        if (blocks is null || blocks.Count == 0)
        {
            SendChat(player, "No blocks configured for this map.");
            return;
        }

        _entityManager.RemoveAll(immediate: true);
        Core.Scheduler.NextTick(() =>
        {
            foreach (var cfg in blocks)
            {
                if (cfg is null) continue;
                _entityManager.Spawn(cfg);
            }
        });

        SendChat(player, $"Spawned {blocks.Count} blocks.");
    }

    public void OnCmdSave(ICommandContext context)
    {
        if (_editorService is null)
        {
            context.Reply("BlockPasses editor not ready.");
            return;
        }

        _editorService.Save(context.Sender);
    }

    [Command("bp_reload", registerRaw: true, permission: "blockpasses.reload")]
    public void OnCmdReload(ICommandContext context)
    {
        _config = _configService?.LoadConfig() ?? _config;
        _precachingService?.UpdateConfig(_config);

        try
        {
            var mapName = Core.Engine.GlobalVars.MapName.Value;
            ReloadAndApplyMapBlocks(mapName, respawn: true);
        }
        catch
        {
        }

        if (context.Sender is not null)
        {
            SendChatLocalized(context.Sender, "blockpasses.message", _config.Players);
            SendChat(context.Sender, "Configuration reloaded. Note: New models require a map change to take effect.");
        }
    }
}
