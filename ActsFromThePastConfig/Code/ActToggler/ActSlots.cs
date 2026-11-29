namespace ActsFromThePastConfig.ActToggler;

/// <summary>
/// BaseLib's tickboxes are tied to a static bool property. The list of acts is only known at runtime (other mods can add
/// acts too), so each tickbox on the Act Toggler page borrows one of these numbered slots. A slot reads and writes
/// the on/off state of whichever act <see cref="ActPool.SlotActIds"/> assigned to it.
/// </summary>
public static class ActSlots
{
    public const int Count = 48;

    public static bool S00 { get => ActPool.GetSlot(0); set => ActPool.SetSlot(0, value); }
    public static bool S01 { get => ActPool.GetSlot(1); set => ActPool.SetSlot(1, value); }
    public static bool S02 { get => ActPool.GetSlot(2); set => ActPool.SetSlot(2, value); }
    public static bool S03 { get => ActPool.GetSlot(3); set => ActPool.SetSlot(3, value); }
    public static bool S04 { get => ActPool.GetSlot(4); set => ActPool.SetSlot(4, value); }
    public static bool S05 { get => ActPool.GetSlot(5); set => ActPool.SetSlot(5, value); }
    public static bool S06 { get => ActPool.GetSlot(6); set => ActPool.SetSlot(6, value); }
    public static bool S07 { get => ActPool.GetSlot(7); set => ActPool.SetSlot(7, value); }
    public static bool S08 { get => ActPool.GetSlot(8); set => ActPool.SetSlot(8, value); }
    public static bool S09 { get => ActPool.GetSlot(9); set => ActPool.SetSlot(9, value); }
    public static bool S10 { get => ActPool.GetSlot(10); set => ActPool.SetSlot(10, value); }
    public static bool S11 { get => ActPool.GetSlot(11); set => ActPool.SetSlot(11, value); }
    public static bool S12 { get => ActPool.GetSlot(12); set => ActPool.SetSlot(12, value); }
    public static bool S13 { get => ActPool.GetSlot(13); set => ActPool.SetSlot(13, value); }
    public static bool S14 { get => ActPool.GetSlot(14); set => ActPool.SetSlot(14, value); }
    public static bool S15 { get => ActPool.GetSlot(15); set => ActPool.SetSlot(15, value); }
    public static bool S16 { get => ActPool.GetSlot(16); set => ActPool.SetSlot(16, value); }
    public static bool S17 { get => ActPool.GetSlot(17); set => ActPool.SetSlot(17, value); }
    public static bool S18 { get => ActPool.GetSlot(18); set => ActPool.SetSlot(18, value); }
    public static bool S19 { get => ActPool.GetSlot(19); set => ActPool.SetSlot(19, value); }
    public static bool S20 { get => ActPool.GetSlot(20); set => ActPool.SetSlot(20, value); }
    public static bool S21 { get => ActPool.GetSlot(21); set => ActPool.SetSlot(21, value); }
    public static bool S22 { get => ActPool.GetSlot(22); set => ActPool.SetSlot(22, value); }
    public static bool S23 { get => ActPool.GetSlot(23); set => ActPool.SetSlot(23, value); }
    public static bool S24 { get => ActPool.GetSlot(24); set => ActPool.SetSlot(24, value); }
    public static bool S25 { get => ActPool.GetSlot(25); set => ActPool.SetSlot(25, value); }
    public static bool S26 { get => ActPool.GetSlot(26); set => ActPool.SetSlot(26, value); }
    public static bool S27 { get => ActPool.GetSlot(27); set => ActPool.SetSlot(27, value); }
    public static bool S28 { get => ActPool.GetSlot(28); set => ActPool.SetSlot(28, value); }
    public static bool S29 { get => ActPool.GetSlot(29); set => ActPool.SetSlot(29, value); }
    public static bool S30 { get => ActPool.GetSlot(30); set => ActPool.SetSlot(30, value); }
    public static bool S31 { get => ActPool.GetSlot(31); set => ActPool.SetSlot(31, value); }
    public static bool S32 { get => ActPool.GetSlot(32); set => ActPool.SetSlot(32, value); }
    public static bool S33 { get => ActPool.GetSlot(33); set => ActPool.SetSlot(33, value); }
    public static bool S34 { get => ActPool.GetSlot(34); set => ActPool.SetSlot(34, value); }
    public static bool S35 { get => ActPool.GetSlot(35); set => ActPool.SetSlot(35, value); }
    public static bool S36 { get => ActPool.GetSlot(36); set => ActPool.SetSlot(36, value); }
    public static bool S37 { get => ActPool.GetSlot(37); set => ActPool.SetSlot(37, value); }
    public static bool S38 { get => ActPool.GetSlot(38); set => ActPool.SetSlot(38, value); }
    public static bool S39 { get => ActPool.GetSlot(39); set => ActPool.SetSlot(39, value); }
    public static bool S40 { get => ActPool.GetSlot(40); set => ActPool.SetSlot(40, value); }
    public static bool S41 { get => ActPool.GetSlot(41); set => ActPool.SetSlot(41, value); }
    public static bool S42 { get => ActPool.GetSlot(42); set => ActPool.SetSlot(42, value); }
    public static bool S43 { get => ActPool.GetSlot(43); set => ActPool.SetSlot(43, value); }
    public static bool S44 { get => ActPool.GetSlot(44); set => ActPool.SetSlot(44, value); }
    public static bool S45 { get => ActPool.GetSlot(45); set => ActPool.SetSlot(45, value); }
    public static bool S46 { get => ActPool.GetSlot(46); set => ActPool.SetSlot(46, value); }
    public static bool S47 { get => ActPool.GetSlot(47); set => ActPool.SetSlot(47, value); }
}
