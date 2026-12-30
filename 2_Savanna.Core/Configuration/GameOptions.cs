using Savanna.Core.Constants;

namespace Savanna.Core.Configuration;

public class GameOptions
{
    public int FieldWidth { get; init; } = GameDefaults.FieldWidth;
    public int FieldHeight { get; init; } = GameDefaults.FieldHeight;
    public int TickMilliseconds { get; init; } = GameDefaults.TickMilliseconds;
    public double MoveHealthCost { get; init; } = GameDefaults.MoveHealthCost;
    public double HealthGainOnEat { get; init; } = GameDefaults.HealthGainOnEat;
    public int RoundMilliseconds { get; init; } = GameDefaults.RoundMilliseconds;
    public int BirthRoundsRequired { get; init; } = GameDefaults.BirthRoundsRequired;
    public int BirthRange { get; init; } = GameDefaults.BirthRange;

    // Validation method to ensure that the game options are set correctly
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(FieldWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(FieldHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(TickMilliseconds);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(RoundMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(BirthRoundsRequired);
        ArgumentOutOfRangeException.ThrowIfNegative(BirthRange);

        if (!double.IsFinite(MoveHealthCost) || MoveHealthCost < 0)
            throw new ArgumentException("Move health cost cannot be negative", nameof(MoveHealthCost));

        if (!double.IsFinite(HealthGainOnEat) || HealthGainOnEat < 0)
            throw new ArgumentException("Health gained from eating cannot be negative", nameof(HealthGainOnEat));
    }
}
