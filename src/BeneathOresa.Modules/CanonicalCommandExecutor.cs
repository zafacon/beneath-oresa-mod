namespace BeneathOresa.Modules;

/// <summary>Single-grammar execution surface for command transports.</summary>
public sealed class CanonicalCommandExecutor
{
    private readonly CommandTextParser parser;
    private readonly CommandGrammar grammar;

    public CanonicalCommandExecutor(CommandGrammar grammar)
    {
        this.grammar = grammar;
        parser = new CommandTextParser(grammar ?? throw new ArgumentNullException(nameof(grammar)));
    }

    public CommandOutcome ExecuteDetailed(string input)
    {
        input = input.Trim();
        if (input.Equals("help", StringComparison.OrdinalIgnoreCase) || input.StartsWith("help ", StringComparison.OrdinalIgnoreCase))
        {
            var help = new CommandHelp(grammar).Query(input.Length == 4 ? null : input[5..]);
            return help.Success ? CommandOutcome.Ok(string.Join(Environment.NewLine, help.Operations.Select(o => o.Syntax + " — " + o.Description))) : CommandOutcome.Failure(help.Title);
        }
        try { return parser.Execute(input); }
        catch (Exception ex) { return CommandOutcome.Failure("Command failed: " + ex.Message); }
    }

    public string Execute(string input) => ExecuteDetailed(input).Message;
}
