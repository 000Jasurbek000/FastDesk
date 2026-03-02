using FastDeskBot.Repositories;
using System.Collections.Concurrent;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace FastDeskBot;

internal class Program
{
    private static TelegramBotClient? _bot;

    private static readonly ConcurrentDictionary<long, string> ChatToCafe = new();

    private static async Task Main(string[] args)
    {
        var db = new Db();

        var token = SettingsRepository.Get(db, "BotToken");
        if (string.IsNullOrWhiteSpace(token))
        {
            Console.WriteLine("XATO: BotToken DB'da topilmadi (dbo.AppSettings).");
            return;
        }

        _bot = new TelegramBotClient(token);

        using var cts = new CancellationTokenSource();

        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = Array.Empty<UpdateType>()
        };

        // ✅ Named argument emas — versiya muammosi bo‘lmasin
        _bot.StartReceiving(
            HandleUpdateAsync,
            HandleErrorAsync,
            receiverOptions,
            cts.Token
        );

        Console.WriteLine("FastDeskBot ishga tushdi... (CTRL+C bilan to'xtatish)");

        Console.CancelKeyPress += (s, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        try
        {
            await Task.Delay(Timeout.Infinite, cts.Token);
        }
        catch (TaskCanceledException) { }
    }

    private static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
    {
        if (update.Type != UpdateType.Message) return;

        var msg = update.Message;
        if (msg == null) return;

        var db = new Db(); // soddaroq: har update’da olish (xohlasang keyin optimize qilamiz)

        if (!string.IsNullOrWhiteSpace(msg.Text) && msg.Text.StartsWith("/start"))
        {
            var cafeCode = ExtractStartPayload(msg.Text);

            if (string.IsNullOrWhiteSpace(cafeCode))
            {
                await botClient.SendMessage(
                    chatId: msg.Chat.Id,
                    text: "❗ Iltimos QR kod orqali kiring (masalan: /start).",
                    cancellationToken: ct
                );
                return;
            }

            if (!CafeRepository.Exists(db, cafeCode))
            {
                await botClient.SendMessage(
                    chatId: msg.Chat.Id,
                    text: "❌ Bu filial topilmadi.\nTo‘g‘ri QR kodni skaner qiling.",
                    cancellationToken: ct
                );
                Console.WriteLine($"START REJECTED: chatId={msg.Chat.Id} cafeCode={cafeCode}");
                return;
            }

            ChatToCafe[msg.Chat.Id] = cafeCode;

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

            Console.WriteLine($"START: chatId={msg.Chat.Id} cafeCode={cafeCode}");
            return;
        }

        if (msg.Contact != null)
        {
            var phone = (msg.Contact.PhoneNumber ?? "").Trim();
            var chatId = msg.Chat.Id;

            if (!ChatToCafe.TryGetValue(chatId, out var cafeCode) || string.IsNullOrWhiteSpace(cafeCode))
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: "❗ Qaysi filial ekanini aniqlay olmadim.\nIltimos QR kodni qayta skaner qilib /start bosing.",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct
                );
                return;
            }

            if (!CafeRepository.Exists(db, cafeCode))
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: "❌ Bu filial topilmadi.\nTo‘g‘ri QR kodni skaner qiling.",
                    replyMarkup: new ReplyKeyboardRemove(),
                    cancellationToken: ct
                );
                Console.WriteLine($"CONTACT REJECTED: chatId={chatId} cafeCode={cafeCode}");
                return;
            }

            ClientRepository.UpsertClient(db, chatId, phone, cafeCode);
            OrderRepository.InsertOrder(db, chatId, phone, cafeCode);

            await botClient.SendMessage(
                chatId: chatId,
                text: "✅ Rahmat! So‘rovingiz qabul qilindi.\nKassir tasdiqlagach sizga kod yuboramiz.",
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: ct
            );

            Console.WriteLine($"SAQLANDI: cafeCode={cafeCode} phone={phone} chatId={chatId}");
        }
    }

    private static string? ExtractStartPayload(string text)
    {
        var t = (text ?? "").Trim();
        if (!t.StartsWith("/start")) return null;

        var rest = t.Length > 6 ? t.Substring(6).Trim() : "";
        if (string.IsNullOrWhiteSpace(rest)) return null;

        var parts = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0].Trim() : null;
    }

    private static Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken ct)
    {
        Console.WriteLine("XATO: " + exception.Message);
        return Task.CompletedTask;
    }
}
