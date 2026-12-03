// Calc.csx
// Demonstrating different numerical methods using C# Scripting
//
void echo(object value) => Console.WriteLine(value);

echo("2026 - 1990 = " + (2026 - 1990));

// In C#, the underscore in 1_000_000 is a digit separator.
// It improves readability and doesn’t change the numeric value.
int million = 1_000_000;

echo("One Million x 2 = " + million*2);

static int AddWithoutPlus(int a, int b)
{
    while (b != 0)
    {
        int carry = a & b;
        a = a ^ b;
        b = carry << 1;
    }

    return a;
}

echo("10 + 2 = " + AddWithoutPlus(10, 2));

// Dotnet-Script Args.Count
// CSX           Args.Length
if (Args.Length < 2)
{
    echo("Usage: dotnet-script calc.csx -- <number1> <number2>");
    return;
}

double number1 = double.Parse(Args[0]);
int number2 = int.Parse(Args[1]);

// Example usage: CSX Calc.csx -- 123.46 52
double Number1 = double.Parse(Args[0]);
int    Number2 = int.Parse(Args[1]);
echo("Number1 = " + Number1);
echo("Number2 = " + Number2);
echo("Number1 x Number2 = " + Number1*Number2);
