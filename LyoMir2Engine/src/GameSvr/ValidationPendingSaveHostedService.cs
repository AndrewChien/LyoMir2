using Microsoft.Extensions.Hosting;
using System.Text;
using SystemModule;

namespace GameSvr
{
    internal sealed class ValidationPendingSaveOptions
    {
        public string Account { get; set; }

        public string CharacterName { get; set; }

        public int SessionId { get; set; }

        public int Level { get; set; } = 41;

        public int Gold { get; set; } = 67890;

        public string TriggerFilePath { get; set; }

        public string ReadyFilePath { get; set; }
    }

    internal sealed class ValidationPendingSaveHostedService : BackgroundService
    {
        private readonly ValidationPendingSaveOptions _options;

        public ValidationPendingSaveHostedService(ValidationPendingSaveOptions options)
        {
            _options = options;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_options == null ||
                string.IsNullOrWhiteSpace(_options.Account) ||
                string.IsNullOrWhiteSpace(_options.CharacterName))
            {
                return;
            }

            var deadlineUtc = DateTime.UtcNow.AddSeconds(30);
            while (!stoppingToken.IsCancellationRequested && DateTime.UtcNow < deadlineUtc)
            {
                if (M2Share.boStartReady &&
                    M2Share.FrontEngine != null &&
                    M2Share.DataServer != null &&
                    M2Share.DataServer.IsConnectedForValidation)
                {
                    if (!string.IsNullOrWhiteSpace(_options.TriggerFilePath) &&
                        !File.Exists(_options.TriggerFilePath))
                    {
                        await DelayNextPoll(stoppingToken);
                        continue;
                    }

                    QueuePendingSave();
                    return;
                }

                if (!await DelayNextPoll(stoppingToken))
                {
                    return;
                }
            }

            M2Share.ErrorMessage("[DBSaveDrain] 验证 pending 角色保存排队超时。");
        }

        private static async Task<bool> DelayNextPoll(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(100, stoppingToken);
                return true;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return false;
            }
        }

        private void QueuePendingSave()
        {
            var humanData = CreateHumData(_options.Account, _options.CharacterName);
            humanData.Data.Abil.Level = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, _options.Level));
            humanData.Data.nGold = _options.Gold;

            M2Share.FrontEngine.AddToSaveRcdList(new TSaveRcd
            {
                sAccount = _options.Account,
                sChrName = _options.CharacterName,
                nSessionID = Math.Max(1, _options.SessionId),
                HumanRcd = humanData
            });

            var pending = M2Share.FrontEngine.PendingDbWriteCountForValidation();
            var message = "[DBSaveDrain] 验证 pending 角色保存已排队: account="
                + _options.Account
                + ", char="
                + _options.CharacterName
                + ", pending="
                + pending;
            M2Share.MainOutMessage(message);

            if (!string.IsNullOrWhiteSpace(_options.ReadyFilePath))
            {
                var directory = Path.GetDirectoryName(_options.ReadyFilePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(_options.ReadyFilePath, message, Encoding.UTF8);
            }
        }

        private static THumDataInfo CreateHumData(string account, string charName)
        {
            var result = new THumDataInfo();
            result.Header.sName = charName;
            result.Header.sAccount = account;
            result.Data.Initialization();
            result.Data.sAccount = account;
            result.Data.sCharName = charName;
            FillArray(result.Data.HumItems);
            FillArray(result.Data.BagItems);
            FillArray(result.Data.StorageItems);
            FillArray(result.Data.Magic);
            return result;
        }

        private static void FillArray<T>(T[] values) where T : class, new()
        {
            if (values == null)
            {
                return;
            }

            for (var i = 0; i < values.Length; i++)
            {
                values[i] ??= new T();
            }
        }
    }
}
