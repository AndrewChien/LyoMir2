using System.Collections.ObjectModel;
using SystemModule;

namespace GameSvr
{
    public sealed class GuildDynamicVariablesSnapshot
    {
        private static readonly ReadOnlyDictionary<string, GuildDynamicVariableSnapshot> EmptyVariables =
            new(new Dictionary<string, GuildDynamicVariableSnapshot>(StringComparer.OrdinalIgnoreCase));

        internal static readonly GuildDynamicVariablesSnapshot Empty = new(EmptyVariables);

        private GuildDynamicVariablesSnapshot(
            ReadOnlyDictionary<string, GuildDynamicVariableSnapshot> variables)
        {
            Variables = variables;
        }

        public IReadOnlyDictionary<string, GuildDynamicVariableSnapshot> Variables { get; }

        public bool TryGetValue(string name, out GuildDynamicVariableSnapshot variable)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                variable = null;
                return false;
            }

            return Variables.TryGetValue(name, out variable);
        }

        internal static GuildDynamicVariablesSnapshot Create(
            IReadOnlyDictionary<string, TDynamicVar> variables)
        {
            if (variables == null || variables.Count == 0)
            {
                return Empty;
            }

            var snapshot = new Dictionary<string, GuildDynamicVariableSnapshot>(
                variables.Count,
                StringComparer.OrdinalIgnoreCase);
            foreach ((string key, TDynamicVar variable) in variables)
            {
                if (string.IsNullOrWhiteSpace(key) || variable == null)
                {
                    continue;
                }

                snapshot[key] = new GuildDynamicVariableSnapshot(
                    variable.sName ?? key,
                    variable.VarType,
                    variable.nInternet,
                    variable.sString ?? string.Empty);
            }

            return new GuildDynamicVariablesSnapshot(
                new ReadOnlyDictionary<string, GuildDynamicVariableSnapshot>(snapshot));
        }
    }

    public sealed class GuildDynamicVariableSnapshot
    {
        internal GuildDynamicVariableSnapshot(
            string name,
            VarType variableType,
            int integerValue,
            string stringValue)
        {
            Name = name;
            VariableType = variableType;
            IntegerValue = integerValue;
            StringValue = stringValue;
        }

        public string Name { get; }

        public VarType VariableType { get; }

        public int IntegerValue { get; }

        public string StringValue { get; }
    }

    internal enum GuildDynamicVariableCalculationResult
    {
        Updated,
        NotFound,
        UnsupportedOperation,
        DivisionByZero
    }

    internal enum GuildDynamicVariableLoadResult
    {
        Updated,
        Added,
        TypeMismatch
    }
}
