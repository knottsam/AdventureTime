using PipGame;

var opt = new AppOptions();
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--test" when i + 1 < args.Length:
            opt.TestScript = args[++i];
            break;
        case "--out" when i + 1 < args.Length:
            opt.OutDir = args[++i];
            break;
        case "--mute":
            opt.Mute = true;
            break;
        case "--silent":
            opt.Silent = true;
            break;
        case "--dump-audio" when i + 1 < args.Length:
            PipGame.Core.Audio.Dump(args[++i]);
            return 0;
    }
}

using var game = new PipApp(opt);
game.Run();
return PipGame.Testing.TestRunner.ExitCode;
