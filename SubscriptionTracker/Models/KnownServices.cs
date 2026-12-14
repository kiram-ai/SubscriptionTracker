using System;
using System.Collections.Generic;
using System.Text;

namespace SubscriptionTracker.Models;


public record KnownService(string Name, int CategoryId);

public static class KnownServices
{
    public static readonly List<KnownService> All = new()
    {
        new("Яндекс Плюс", 1),
        new("Кинопоиск", 1),
        new("Okko", 1),
        new("Иви", 1),
        new("YouTube Premium", 1),
        new("Netflix", 1),
        new("Spotify", 2),
        new("VK Музыка", 2),
        new("Apple Music", 2),
        new("Яндекс 360", 3),
        new("Google One", 3),
        new("iCloud+", 3),
        new("Microsoft 365", 4),
        new("Adobe Creative Cloud", 4),
        new("ChatGPT Plus", 4),
        new("Claude Pro", 4),
        new("Xbox Game Pass", 4),
        new("PlayStation Plus", 4),
        new("Telegram Premium", 5),
        new("VPN", 5)
    };
}