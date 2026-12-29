if (args.Length != 2) throw new ArgumentException("Expected unpacked pak root and new output root");
MenuPatch.Generate(args[0], args[1]);
