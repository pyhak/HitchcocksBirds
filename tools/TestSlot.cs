using HitchcocksBirds;
using System;

class TestSlot
{
    static void Main()
    {
        if (!SingleSlot.Accept(0, 0, 0, -1) || !SingleSlot.Accept(1, 1, 0, 181))
            throw new Exception("Fresh or restore rejected");
        foreach (var args in new[] {
            new[] { 0, 0, 1, -1 }, new[] { 1, 1, 1, 181 },
            new[] { 1, 0, 0, -1 }, new[] { 1, 1, 0, -1 },
            new[] { 2, 1, 0, 181 }, new[] { 1, 2, 0, 181 } })
            if (SingleSlot.Accept(args[0], args[1], args[2], args[3]))
                throw new Exception("Ambiguous slot accepted");
        Console.WriteLine("Slot checks passed");
    }
}
