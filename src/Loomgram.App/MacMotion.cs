using System;
using Loom;


namespace Loomgram;

internal static class MacMotion
{
    private static double Coordinate(double t, double a, double b)
    {
        double u = 1.0 - t;

        return 3.0 * u * u * t * a
            + 3.0 * u * t * t * b
            + t * t * t;
    }

    private static double Bezier(
        double x,
        double x1,
        double y1,
        double x2,
        double y2)
    {
        double t = x;

        for (int i = 0; i < 8; i++)
        {
            double error = Coordinate(t, x1, x2) - x;

            if (Math.Abs(error) < 1e-12)
                return Coordinate(t, y1, y2);

            double u = 1.0 - t;

            double slope = 3.0 * u * u * x1
                         + 6.0 * u * t * (x2 - x1)
                         + 3.0 * t * t * (1.0 - x2);

            if (Math.Abs(slope) < 1e-6)
                break;

            t -= error / slope;

            if (t < 0 || t > 1)
                break;
        }

        double low = 0;
        double high = 1;
        t = x;

        for (int i = 0; i < 64; i++)
        {
            double value = Coordinate(t, x1, x2);

            if (Math.Abs(value - x) < 1e-12)
                break;

            if (value < x)
                low = t;

            else
                high = t;

            t = (low + high) * 0.5;
        }


        return Coordinate(t, y1, y2);
    }

    internal static LoomArgument Ease(LoomArguments args)
    {
        if (args.Count != 2)
            return default;

        double x = args[0].ToDouble();
        string curve = args[1].ToText();

        if (double.IsNaN(x) || x <= 0)
            return 0.0;

        if (x >= 1)
            return 1.0;

        return curve switch
        {
            "linear" => x,
            "easeIn" => Bezier(x, 0.42, 0, 1, 1),
            "easeOut" => Bezier(x, 0, 0, 0.58, 1),
            "easeInOut" => Bezier(x, 0.42, 0, 0.58, 1),
            "default" => Bezier(x, 0.25, 0.1, 0.25, 1),
            _ => x
        };
    }

    internal static LoomArgument SpringRemaining(LoomArguments args)
    {
        if (args.Count != 3)
            return default;

        double time = args[0].ToDouble();
        double frequency = args[1].ToDouble();
        double damping = args[2].ToDouble();


        if (!double.IsFinite(time) ||
            !double.IsFinite(frequency) ||
            !double.IsFinite(damping))
            return default;

        if (time <= 0 || frequency <= 0)
            return 1.0;

        damping = Math.Max(0, damping);

        if (damping < 1.0)
        {
            double damped = frequency * Math.Sqrt(1.0 - damping * damping);
            double decay = damping * frequency;

            return Math.Exp(-decay * time) *
                (Math.Cos(damped * time) +
                decay / damped * Math.Sin(damped * time));
        }

        return Math.Exp(-frequency * time) *
            (1.0 + frequency * time);
    }
}

