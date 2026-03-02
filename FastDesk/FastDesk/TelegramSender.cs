using System.Threading.Tasks;
using Telegram.Bot;

namespace FastDesk
{
    public static class TelegramSender
    {
        /// <summary>
        /// Har chaqirilganda botni DB'dagi token bilan yaratamiz
        /// </summary>
        private static TelegramBotClient CreateBot()
        {
            var token = SettingsRepository.Get("BotToken");

            if (string.IsNullOrWhiteSpace(token))
                return null; // bot ulanmagan

            return new TelegramBotClient(token);
        }

        public static Task SendConfirmedAsync(long chatId, string code)
        {
            var bot = CreateBot();
            if (bot == null)
                return Task.CompletedTask;

            var text =
                "✅ Buyurtmangiz tasdiqlandi!\n" +
                "📌 Kod: " + code + "\n\n" +
                "Iltimos, shu kod bilan kuting.";

            return bot.SendMessage(chatId: chatId, text: text);
        }

        public static Task SendReadyAsync(long chatId, string code, string durationText)
        {
            var bot = CreateBot();
            if (bot == null)
                return Task.CompletedTask;

            var text =
                "🍔✅ Buyurtmangiz tayyor!\n" +
                "📌 Kod: " + code + "\n" +
                "⏱ Tayyor bo‘lish vaqti: " + durationText + "\n\n" +
                "Iltimos, kassa yoniga boring.";

            return bot.SendMessage(chatId: chatId, text: text);
        }
    }
}
