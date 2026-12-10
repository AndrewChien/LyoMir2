using System;
using System.Data;

namespace SystemModule.Common
{
    public static class DatabaseParameterUtil
    {
        public static IDbDataParameter AddParameter(IDbCommand command, string name, object value)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("SQL 参数名不能为空。", nameof(name));
            }

            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            SetParameterValue(parameter, value);
            command.Parameters.Add(parameter);
            return parameter;
        }

        public static void SetParameterValue(IDbDataParameter parameter, object value)
        {
            if (parameter == null)
            {
                throw new ArgumentNullException(nameof(parameter));
            }

            if (value is byte[])
            {
                parameter.DbType = DbType.Binary;
            }

            parameter.Value = value ?? DBNull.Value;
        }
    }
}
