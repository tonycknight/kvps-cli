namespace kvps

open System
open McMaster.Extensions.CommandLineUtils
open Microsoft.Extensions.DependencyInjection

module ProgramBootstrap =
  open System.Runtime.InteropServices
  open kvps.Reflection

  let internal isSupportedOs () =
    RuntimeInformation.IsOSPlatform(OSPlatform.Windows)

  let internal checkIfSupportedOs () =
    if isSupportedOs () |> not then
      failwith "Unsupported OS! Apologies, only Windows is supported."

  let internal serviceCollection () =
    let c = new ServiceCollection()

    c
      .AddSingleton(typedefof<Config.IConfigRepository>, typedefof<Config.EnvVarsConfigRepository>)
      .AddTransient(typedefof<Config.IConfigProvider>, typedefof<Config.AggregateConfigProvider>)
      .AddSingleton(typedefof<KeyValues.IKeyValueRepository>, typedefof<KeyValues.LiteDbKeyValueRepository>)
      .AddSingleton(typedefof<KeyValues.IKeyValueImporter>, typedefof<KeyValues.KeyValueImporter>)
      .BuildServiceProvider()

module Program =

  [<EntryPoint>]
  let main argv =

    let appName = "kvps"

    try
      ProgramBootstrap.checkIfSupportedOs ()

      use app = new CommandLineApplication()
      app.Name <- appName
      app.Description <- Help.appDescription false
      app.UnrecognizedArgumentHandling <- UnrecognizedArgumentHandling.Throw
      app.MakeSuggestionsInErrorMessage <- true

      let opt = app.HelpOption(true)

      let sp = ProgramBootstrap.serviceCollection ()

      app.Command("set", Commands.Application.setValueCmd sp) |> ignore
      app.Command("get", Commands.Application.getValueCmd sp) |> ignore
      app.Command("del", Commands.Application.deleteKeyCmd sp) |> ignore
      app.Command("list", Commands.Application.listKeysCmd sp) |> ignore
      app.Command("db", Commands.Application.dbCmd sp) |> ignore
      app.Command("about", Commands.Application.aboutCmd sp) |> ignore

      app.OnExecute(fun () -> app.ShowHelp())

      argv |> app.Execute

    with
    | :? UnrecognizedCommandParsingException as ex ->
      ex.Message |> Strings.red |> System.Console.Error.WriteLine

      let cmd =
        match ex.Command.Parent with
        | null -> appName
        | _ -> sprintf "%s %s" appName ex.Command.Name

      let matches = ex.NearestMatches |> Seq.map (sprintf "%s %s" cmd) |> Array.ofSeq

      if matches.Length > 0 then
        System.Console.Error.WriteLine "Did you mean one of these commands?"
        matches |> Seq.iter System.Console.Error.WriteLine

      Bool.toRc false
    | ex ->
      ex.Message |> Strings.red |> System.Console.Error.WriteLine
      Bool.toRc false
