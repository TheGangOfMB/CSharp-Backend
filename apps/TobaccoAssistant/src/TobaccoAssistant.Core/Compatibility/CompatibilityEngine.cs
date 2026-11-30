using TobaccoAssistant.Core.Models;
using TobaccoAssistant.Core.Text;

namespace TobaccoAssistant.Core.Compatibility;

/// <summary>
/// Проверка совместимости. Учитывает: явные записи с источниками, систему посадки (серию расходников),
/// допустимое сопротивление устройства и соответствие мощности устройства рекомендуемому диапазону расходника.
/// </summary>
public static class CompatibilityEngine
{
    public static CompatibilityResult Check(Product a, Product b, CompatibilityLink? link)
    {
        // порядок аргументов не важен
        var device = a.IsDevice ? a : b.IsDevice ? b : null;
        var consumable = a.IsConsumable ? a : b.IsConsumable ? b : null;
        if (device is null || consumable is null || ReferenceEquals(device, consumable))
        {
            return new CompatibilityResult
            {
                Level = CompatibilityLevel.Unknown,
                Headline = "Выберите одно устройство и один расходник",
                Reasons = [new(ReasonKind.Info, "Проверка работает для пары «POD-система + картридж/испаритель».")],
            };
        }

        var reasons = new List<CompatibilityReason>();
        var sources = new List<string>();
        CompatibilityLevel level;
        string headline;

        bool samePlatform = !string.IsNullOrWhiteSpace(device.Platform) && !string.IsNullOrWhiteSpace(consumable.Platform)
                            && string.Equals(Norm(device.Platform), Norm(consumable.Platform), StringComparison.OrdinalIgnoreCase);
        bool platformsKnown = !string.IsNullOrWhiteSpace(device.Platform) && !string.IsNullOrWhiteSpace(consumable.Platform);

        if (link is not null)
        {
            level = link.Level;
            headline = level switch
            {
                CompatibilityLevel.Confirmed => $"{consumable.Name} подходит к {device.Name}",
                CompatibilityLevel.Limited => $"{consumable.Name} работает с {device.Name} с ограничениями",
                CompatibilityLevel.Incompatible => $"{consumable.Name} не подходит к {device.Name}",
                _ => "Проверенных данных о совместимости нет",
            };
            var kind = level switch
            {
                CompatibilityLevel.Confirmed => ReasonKind.Positive,
                CompatibilityLevel.Limited => ReasonKind.Warning,
                CompatibilityLevel.Incompatible => ReasonKind.Problem,
                _ => ReasonKind.Info,
            };
            if (level == CompatibilityLevel.Confirmed)
                reasons.Add(new(ReasonKind.Positive, "Совместимость указана производителем или подтверждённым источником."));
            if (!string.IsNullOrWhiteSpace(link.Note)) reasons.Add(new(kind, link.Note));
            if (!string.IsNullOrWhiteSpace(link.SourceUrl)) sources.Add(link.SourceUrl);
        }
        else if (samePlatform)
        {
            level = CompatibilityLevel.Unknown;
            headline = "Та же серия расходников, но совместимость не подтверждена";
            reasons.Add(new(ReasonKind.Info, $"И устройство, и расходник относятся к системе «{device.Platform}», однако в базе нет подтверждения производителя для этой пары."));
            reasons.Add(new(ReasonKind.Info, "Уточните по инструкции или упаковке перед продажей."));
        }
        else if (platformsKnown)
        {
            level = CompatibilityLevel.Incompatible;
            headline = $"{consumable.Name} не подходит к {device.Name}";
            reasons.Add(new(ReasonKind.Problem,
                $"Разные системы посадки: {device.Name} рассчитан на {Describe(device.Platform, consumable.Category)}, а это {consumable.Category.ToRussian().ToLowerInvariant()} серии «{consumable.Platform}». Конструктивно не устанавливается."));
        }
        else
        {
            level = CompatibilityLevel.Unknown;
            headline = "Недостаточно данных для вывода";
            reasons.Add(new(ReasonKind.Info, "У одного из товаров не указана серия расходников (система посадки). Заполните поле «Платформа» в редакторе каталога."));
        }

        if (level != CompatibilityLevel.Incompatible)
            level = ApplyTechnicalChecks(device, consumable, level, link is not null, reasons);

        return new CompatibilityResult
        {
            Level = level,
            Headline = headline,
            Reasons = reasons,
            Sources = sources.Concat(device.SourceList.Take(1)).Concat(consumable.SourceList.Take(1)).Distinct().ToList(),
            Device = device,
            Consumable = consumable,
        };
    }

    private static CompatibilityLevel ApplyTechnicalChecks(Product device, Product consumable, CompatibilityLevel level, bool hasLink, List<CompatibilityReason> reasons)
    {
        // 1. Сопротивление
        if (consumable.ResistanceOhm is { } r && (device.ResistanceMinOhm is not null || device.ResistanceMaxOhm is not null))
        {
            bool below = device.ResistanceMinOhm is { } min && r < min - 0.0001;
            bool above = device.ResistanceMaxOhm is { } max && r > max + 0.0001;
            var range = Fmt.Range(device.ResistanceMinOhm, device.ResistanceMaxOhm, "Ом");
            if (below || above)
            {
                reasons.Add(new(ReasonKind.Problem,
                    $"Сопротивление {Fmt.Ohm(r)} вне допустимого диапазона устройства ({range}). " +
                    (below ? "Сработает защита устройства от низкого сопротивления — парить не будет." : "Устройство может не распознать испаритель или выдавать слабую мощность.")));
                // Если производитель прямо подтвердил пару — понижаем до «ограничено», иначе — несовместимы
                return hasLink && level == CompatibilityLevel.Confirmed ? CompatibilityLevel.Limited : CompatibilityLevel.Incompatible;
            }
            reasons.Add(new(ReasonKind.Positive, $"Сопротивление {Fmt.Ohm(r)} в допустимом диапазоне устройства ({range})."));
        }

        // 2. Мощность
        if (consumable.PowerMinW is not null || consumable.PowerMaxW is not null)
        {
            var need = Fmt.Range(consumable.PowerMinW, consumable.PowerMaxW, "Вт");
            if (device.PowerMaxW is { } dMax)
            {
                if (consumable.PowerMinW is { } cMin && dMax < cMin - 0.0001)
                {
                    reasons.Add(new(ReasonKind.Warning,
                        $"Устройство выдаёт максимум {Fmt.Num(dMax)} Вт, а расходнику рекомендовано {need}. Будет работать слабее заявленного: меньше пара и вкуса."));
                    if (level == CompatibilityLevel.Confirmed) level = CompatibilityLevel.Limited;
                }
                else if (device.PowerMinW is { } dMin && consumable.PowerMaxW is { } cMax && dMin > cMax + 0.0001)
                {
                    reasons.Add(new(ReasonKind.Warning,
                        $"Минимальная мощность устройства {Fmt.Num(dMin)} Вт выше рекомендованной для расходника ({need}) — риск пригара."));
                    if (level == CompatibilityLevel.Confirmed) level = CompatibilityLevel.Limited;
                }
                else if (consumable.PowerMaxW is { } cMax2 && dMax < cMax2 - 0.0001)
                {
                    reasons.Add(new(ReasonKind.Info,
                        $"Рекомендованная мощность {need}; устройство выдаёт до {Fmt.Num(dMax)} Вт — верхняя часть диапазона недоступна."));
                }
                else
                {
                    reasons.Add(new(ReasonKind.Positive, $"Мощность устройства (до {Fmt.Num(dMax)} Вт) покрывает рекомендованный диапазон расходника ({need})."));
                }
            }
            else
            {
                reasons.Add(new(ReasonKind.Info, $"Рекомендованная мощность расходника {need}; максимальная мощность устройства в базе не указана."));
            }
        }
        return level;
    }

    private static string Describe(string platform, ProductCategory consumableCategory) =>
        consumableCategory == ProductCategory.Coil ? $"испарители/картриджи «{platform}»" : $"картриджи «{platform}»";

    private static string Norm(string s) => s.Trim().Replace(" ", "").Replace("-", "");
}
