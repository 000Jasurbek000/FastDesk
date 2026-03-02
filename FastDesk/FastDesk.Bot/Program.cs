using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using FastDesk;

class Program
{
    private static TelegramBotClient _bot;

    // chatId -> cafeId (QR payload)
    private static readonly Dictionary<long, string> ChatToCafe = new Dictionary<long, string>();

    static void Main(string[] args)
    {
        Run().GetAwaiter().GetResult();
    }

    private static async Task Run()
    {
        var token = SettingsRepository.Get("BotToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            Console.WriteLine("XATO: BotToken DB'da topilmadi. Admin paneldan token saqlang.");
            Console.ReadLine();
            return;
        }

        _bot = new TelegramBotClient(token);

        var cts = new CancellationTokenSource();

        _bot.StartReceiving(
            HandleUpdateAsync,
            HandleErrorAsync,
            new ReceiverOptions { AllowedUpdates = new UpdateType[0] },
            cancellationToken: cts.Token
        );

        Console.WriteLine("Bot ishga tushdi... (Enter bilan to'xtatish)");
        Console.ReadLine();

        cts.Cancel();
        cts.Dispose();
        await Task.Delay(200);
    }

    private static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
    {
        if (update.Type != UpdateType.Message)
            return;

        var msg = update.Message;
        if (msg == null) return;

        // ✅ /start va /start SF_2 ni ushlaymiz
        if (!string.IsNullOrWhiteSpace(msg.Text) && msg.Text.StartsWith("/start"))
        {
            // /start SF_2  -> payload = "SF_2"
            var cafeId = ExtractStartPayload(msg.Text);

            if (string.IsNullOrWhiteSpace(cafeId))
            {
                await botClient.SendMessage(
                    chatId: msg.Chat.Id,
                    text: "❗ Iltimos, QR kod orqali kiring (masalan: ?start=SF_2).",
                    cancellationToken: ct
                );
                return;
            }

            // ✅ 1) ADMIN qo‘shgan cafecode bo‘lsin (Cafes jadvalida bo‘lmasa qabul qilmaymiz)
            if (!CafeRepository.Exists(cafeId))
            {
                await botClient.SendMessage(
                    chatId: msg.Chat.Id,
                    text: "❌ Bu filial topilmadi.\nIltimos, to‘g‘ri QR kodni skaner qiling.",
                    cancellationToken: ct
                );
                Console.WriteLine("START REJECTED: chatId=" + msg.Chat.Id + " cafeId=" + cafeId);
                return;
            }

            ChatToCafe[msg.Chat.Id] = cafeId;

            var kb = new ReplyKeyboardMarkup(
                new[] { KeyboardButton.WithRequestContact("📱 Telefon raqamni yuborish") }
            )
            {
                ResizeKeyboard = true,
                OneTimeKeyboard = true
            };

            await botClient.SendMessage(
                chatId: msg.Chat.Id,
                text: "Assalomu alaykum 👋\nTelefon raqamingizni yuboring:",
                replyMarkup: kb,
                cancellationToken: ct
            );

            Console.WriteLine("START: chatId=" + msg.Chat.Id + " cafeId=" + cafeId);
            return;
        }

        // ✅ contact kelganda
        if (msg.Contact != null)
        {
            var phone = (msg.Contact.PhoneNumber ?? "").Trim();
            var chatId = msg.Chat.Id;

            string cafeId;
            if (!ChatToCafe.TryGetValue(chatId, out cafeId) || string.IsNullOrWhiteSpace(cafeId))
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: "❗ Siz qaysi filial ekanini aniqlay olmadim.\nIltimos QR kodni qayta skaner qilib /start bosing.",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct
                );
                return;
            }

            // ✅ 2) CONTACT paytida ham yana bir marta tekshiramiz (xavfsizlik)
            if (!CafeRepository.Exists(cafeId))
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: "❌ Bu filial topilmadi.\nIltimos, to‘g‘ri QR kodni skaner qiling.",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct
                );
                Console.WriteLine("CONTACT REJECTED: chatId=" + chatId + " cafeId=" + cafeId);
                return;
            }

            // ✅ DB ga yozamiz
            ClientRepository.UpsertClient(chatId, phone, cafeId);
            OrderRepository.InsertOrder(chatId, phone, cafeId);

            await botClient.SendMessage(
                chatId: chatId,
                text: "✅ Rahmat! So‘rovingiz qabul qilindi.\nKassir tasdiqlagach sizga kod yuboramiz.",
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: ct
            );

            Console.WriteLine("SAQLANDI: cafeId=" + cafeId + " phone=" + phone + " chatId=" + chatId);
        }
    }

    private static string ExtractStartPayload(string text)
    {
        // text: "/start" yoki "/start SF_2"
        var t = (text ?? "").Trim();
        if (!t.StartsWith("/start")) return null;

        // "/start" dan keyingi qismi
        var rest = t.Length > 6 ? t.Substring(6).Trim() : "";
        if (string.IsNullOrWhiteSpace(rest)) return null;

        // ba'zida "SF_2@botname" bo'lishi mumkin -> birinchi tokenni olamiz
        var parts = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0].Trim() : null;
    }

    private static Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken ct)
    {
        Console.WriteLine("XATO: " + exception.Message);
        return Task.CompletedTask;
    }
}

// ✅ shu fayl ichida: Cafes jadvalidan tekshiruv
public static class CafeRepository
{
    public static bool Exists(string cafeCode)
    {
        const string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Cafes WHERE CafeCode=@CafeCode) THEN 1 ELSE 0 END;";

        using (var con = new SqlConnection(FastDesk.AppConfig.ConnectionString))
        using (var cmd = new SqlCommand(sql, con))
        {
            cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
            con.Open();
            var v = cmd.ExecuteScalar();
            return Convert.ToInt32(v) == 1;
        }
    }
}
