using Android.Content;
using Android.Graphics;
using Android.Views;

namespace Filee.Android;

public class ConversionWheelView : View
{
    private string[] tools = Array.Empty<string>();
    private int selectedIndex = -1;
    private int fileCount = 0;

    private readonly Paint paint = new(PaintFlags.AntiAlias);

    public event Action<string>? ToolSelected;

    public ConversionWheelView(Context context) : base(context)
    {
        ContentDescription = "Conversion tools";
    }

    public void SetTools(string[] items)
    {
        tools = items ?? Array.Empty<string>();
        selectedIndex = -1;
        Invalidate();
    }

    public void SetFileCount(int count)
    {
        fileCount = Math.Max(0, count);
        Invalidate();
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);

        if (tools.Length == 0)
            return;

        float cx = Width / 2f;
        float cy = Height / 2f;

        float outer = Math.Min(Width, Height) * 0.47f;
        float inner = outer * 0.43f;
        float center = inner * 0.88f;

        float step = 360f / tools.Length;
        float gap = 2f;

        using var outerRect = new RectF(
            cx - outer, cy - outer,
            cx + outer, cy + outer);

        using var innerRect = new RectF(
            cx - inner, cy - inner,
            cx + inner, cy + inner);

        // Outer subtle ambient ring
        paint.SetStyle(Paint.Style.Stroke);
        paint.StrokeWidth = 2f;
        paint.Color = Color.ParseColor("#2B2B38");
        canvas.DrawCircle(cx, cy, outer + 4f, paint);

        for (int i = 0; i < tools.Length; i++)
        {
            float start = -90f + i * step + gap / 2;
            float sweep = step - gap;
            bool isSelected = i == selectedIndex;

            using var path =
                new global::Android.Graphics.Path();

            path.ArcTo(outerRect, start, sweep);
            path.ArcTo(innerRect, start + sweep, -sweep);
            path.Close();

            // Segment background
            paint.SetStyle(Paint.Style.Fill);
            if (isSelected)
            {
                using var shader = new RadialGradient(
                    cx, cy, outer,
                    Color.ParseColor("#A90016"),
                    Color.ParseColor("#E53935"),
                    Shader.TileMode.Clamp!);
                paint.SetShader(shader);
                canvas.DrawPath(path, paint);
                paint.SetShader(null);
            }
            else
            {
                paint.SetShader(null);
                paint.Color = Color.ParseColor("#21212B");
                canvas.DrawPath(path, paint);
            }

            // Segment border
            paint.SetStyle(Paint.Style.Stroke);
            paint.StrokeWidth = isSelected ? 3f : 2f;
            paint.Color = Color.ParseColor(isSelected ? "#FF6B66" : "#3A3A4A");

            canvas.DrawPath(path, paint);

            // Tool label
            double angle =
                (start + sweep / 2) * Math.PI / 180;

            float radius = (outer + inner) / 2;

            float x = cx + radius * (float)Math.Cos(angle);
            float y = cy + radius * (float)Math.Sin(angle);

            paint.SetStyle(Paint.Style.Fill);
            paint.Color = isSelected ? Color.White : Color.ParseColor("#E4E4EE");
            paint.TextAlign = Paint.Align.Center;
            paint.TextSize = outer * 0.115f;
            paint.FakeBoldText = true;

            float baseline = y -
                (paint.Ascent() + paint.Descent()) / 2;

            canvas.DrawText(tools[i], x, baseline, paint);
        }

        // Center background
        paint.SetShader(null);
        paint.SetStyle(Paint.Style.Fill);
        paint.Color = Color.ParseColor("#13131A");

        canvas.DrawCircle(cx, cy, center, paint);

        // Center border
        paint.SetStyle(Paint.Style.Stroke);
        paint.StrokeWidth = selectedIndex >= 0 ? 4f : 3f;
        paint.Color = Color.ParseColor(selectedIndex >= 0 ? "#E53935" : "#444458");

        canvas.DrawCircle(cx, cy, center, paint);

        // Dynamic file count
        paint.SetStyle(Paint.Style.Fill);
        paint.TextAlign = Paint.Align.Center;
        paint.Color = Color.White;
        paint.TextSize = outer * 0.16f;
        paint.FakeBoldText = true;

        string countLabel = fileCount == 1
            ? "1 file"
            : $"{fileCount} files";

        // Keep longer counts inside the center circle.
        float maxWidth = center * 1.65f;

        while (paint.MeasureText(countLabel) > maxWidth &&
               paint.TextSize > 10f)
        {
            paint.TextSize -= 1f;
        }

        canvas.DrawText(
            countLabel,
            cx,
            cy - outer * 0.02f,
            paint);

        paint.FakeBoldText = false;
        paint.Color = Color.ParseColor(selectedIndex >= 0 ? "#FF5A57" : "#B8B8C5");
        paint.TextSize = outer * 0.105f;

        canvas.DrawText(
            "Selected",
            cx,
            cy + outer * 0.15f,
            paint);
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e == null || tools.Length == 0)
            return false;

        if (e.Action != MotionEventActions.Up)
            return true;

        float dx = e.GetX() - Width / 2f;
        float dy = e.GetY() - Height / 2f;

        float distance = MathF.Sqrt(dx * dx + dy * dy);

        float outer = Math.Min(Width, Height) * 0.47f;
        float inner = outer * 0.43f;

        if (distance < inner || distance > outer)
            return true;

        float angle =
            MathF.Atan2(dy, dx) * 180f / MathF.PI;

        angle = (angle + 90f + 360f) % 360f;

        int index = (int)(angle / (360f / tools.Length));

        selectedIndex = Math.Clamp(
            index, 0, tools.Length - 1);

        ToolSelected?.Invoke(tools[selectedIndex]);

        PerformClick();
        Invalidate();

        return true;
    }

    public override bool PerformClick()
    {
        base.PerformClick();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            paint.Dispose();

        base.Dispose(disposing);
    }
}