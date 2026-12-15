using System;
using System.Drawing;

// Behavior of one dog, with no UI, shared by the Windows and the Mac/Linux apps.
// All coordinates are screen units chosen by the caller; x/y is the top-left corner of the dog's window.
enum State { Idle, Blink, Sit, Walk, Run, Sleep, Stretch, Love, Jump, Fall, Land, Drag }

class Brain
{
    public const int NameBand = 34; // room above the drawing for the name
    public const int Forever = 999999;

    public static readonly string[] Animations = { "idle", "blink", "sit", "walk", "run", "sleep", "stretch", "love", "jump", "fall", "land", "drag" };

    // on-screen size of a frame, the dog's standing height and the empty space above its head
    public readonly int SpriteW, SpriteH, DogH, HeadY, WinW, WinH;
    public readonly int Top; // where the drawing starts: the name band plus the part of a hat above the head

    public State State = State.Idle;
    public string Anim = "idle";
    public int FrameIndex; // which frame of Anim to draw
    public int Ticks, NameTicks;
    public float X, Y;
    public bool FacingLeft;
    public Toy Target; // a toy to run to, set by the window
    public int FoodIn, WaterIn; // ticks until it feels like eating / drinking (0 = now)
    public float Energy = 1, Sleepiness = 1; // breed tilt of what it does when left alone (Breed.Energy / Breed.Sleepiness)

    readonly Func<string, int> frameCount;
    readonly Random rng;
    int frame, duration, stillTicks, lastCursorX, lastCursorY;
    int dragX, dragY, pressX, pressY;
    float fallSpeed;
    Toy bowl;          // the bowl it is walking to
    int visitTicks, meal; // meal: ticks left of the one it is having
    bool pressed, dragging;

    // frameW/H: size of the drawing; top/bottom: first and last row with something drawn in idle_0
    public Brain(int frameW, int frameH, int top, int bottom, int dogHeight, Func<string, int> frameCount, Random rng, int hatHeight = 0)
    {
        this.frameCount = frameCount;
        this.rng = rng;
        DogH = dogHeight;
        float scale = DogH / (float)(bottom - top + 1);
        SpriteW = (int)Math.Round(frameW * scale);
        SpriteH = (int)Math.Round(frameH * scale);
        HeadY = (int)(top * scale);
        WinW = Math.Max(SpriteW, 132) + 40; // 132: a 12-letter name must fit
        Top = NameBand + hatHeight;
        WinH = SpriteH + Top;
        // not all dogs get hungry at the same moment
        int jitter = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this) & 511;
        FoodIn = 500 + jitter;
        WaterIn = 300 + jitter;
    }

    public bool ShowZzz { get { return State == State.Sleep && frame >= frameCount("sleep") - 1; } }

    public void SetState(State s, int length)
    {
        State = s;
        duration = length;
        Ticks = 0;
        frame = 0;
    }

    // left button: localX/Y is the point inside the window
    public void Press(int cursorX, int cursorY, int localX, int localY)
    {
        pressed = true;
        dragging = false;
        pressX = cursorX;
        pressY = cursorY;
        dragX = localX;
        dragY = localY;
    }

    public void Move(int cursorX, int cursorY)
    {
        if (!pressed || dragging) return;
        if (Math.Abs(cursorX - pressX) <= 5 && Math.Abs(cursorY - pressY) <= 5) return;
        dragging = true;
        SetState(State.Drag, Forever);
    }

    public void Release()
    {
        if (!pressed) return;
        pressed = false;
        if (dragging)
        {
            dragging = false;
            fallSpeed = 0;
            SetState(State.Fall, Forever);
        }
        else
        {
            // click: show name and heart
            NameTicks = 90;
            SetState(State.Love, 60);
        }
    }

    // walls of the screen number `current`, moved outward over every screen next to it, so pets can walk across.
    // "Next to it" = touches it sideways and overlaps it vertically (a screen only higher up or lower down does not count).
    // shortcut: the floor stays the one of the screen under the pet, so it steps up or down when two screens have different bottoms;
    // a chain of three screens only works if each one overlaps the first vertically.
    public static void Span(Rectangle[] areas, int current, out int left, out int right)
    {
        int top = areas[current].Top, bottom = areas[current].Bottom;
        left = areas[current].Left;
        right = areas[current].Right;
        for (bool grew = true; grew; )
        {
            grew = false;
            foreach (var a in areas)
            {
                if (a.Top >= bottom || a.Bottom <= top) continue;
                if (a.Left < left && a.Right >= left) { left = a.Left; grew = true; }
                if (a.Right > right && a.Left <= right) { right = a.Right; grew = true; }
            }
        }
    }

    public void Tick(int cursorX, int cursorY, int areaLeft, int areaRight, int areaBottom)
    {
        Ticks++;
        if (NameTicks > 0) NameTicks--;
        if (FoodIn > 0) FoodIn--;
        if (WaterIn > 0) WaterIn--;
        if (meal > 0) meal--;
        float floor = areaBottom - WinH;
        bool cursorMoved = cursorX != lastCursorX || cursorY != lastCursorY;
        lastCursorX = cursorX;
        lastCursorY = cursorY;

        if (State == State.Drag)
        {
            X = cursorX - dragX;
            Y = cursorY - dragY;
            if (cursorMoved) stillTicks = 0;
            else stillTicks++;
        }
        else if (State == State.Fall)
        {
            fallSpeed += 1.5f;
            Y += fallSpeed;
            if (Y >= floor)
            {
                Y = floor;
                SetState(State.Land, 16);
            }
        }
        else
        {
            Y = floor;
            float dx = cursorX - (X + WinW / 2), dy = cursorY - (Y + WinH - DogH / 2);
            double dist = Math.Sqrt(dx * dx + dy * dy);
            bool near = dist < 200;
            if (State != State.Love && State != State.Land)
            {
                if (Target != null && Target.Alive) Chase(areaBottom);
                else if (State != State.Sleep && GoToBowl(areaLeft, areaRight, areaBottom)) { }
                else if (State == State.Sleep)
                {
                    if (dist < 70 && cursorMoved) SetState(State.Stretch, 36);
                }
                else if (near && cursorMoved && dist > 45)
                {
                    if (State != State.Run) SetState(State.Run, Forever);
                    FacingLeft = dx < 0;
                }
                else if (State == State.Run && (!near || !cursorMoved || dist <= 45))
                {
                    SetState(State.Idle, 60 + rng.Next(80));
                }
            }
            float speed = State == State.Walk ? 2.5f : State == State.Run ? 8f : 0;
            X += FacingLeft ? -speed : speed;
            if (X < areaLeft) { X = areaLeft; FacingLeft = false; }
            if (X > areaRight - WinW) { X = areaRight - WinW; FacingLeft = true; }
            if (Ticks > duration) PickNext();
        }
        Animate();
    }

    // a hungry or thirsty dog walks to a bowl that has something left and sits there while it takes one serving.
    // true while it is on its way. There is no eating drawing yet (see ROADMAP), so it sits.
    bool GoToBowl(int areaLeft, int areaRight, int areaBottom)
    {
        if (meal > 0) return false; // finish this one first
        if (bowl == null || !bowl.Alive || bowl.Level == 0)
        {
            float cx = X + WinW / 2;
            bowl = null;
            if (WaterIn <= 0) bowl = Toy.NearestBowl(cx, areaBottom, ToyKind.WaterBowl, areaLeft + WinW / 2, areaRight - WinW / 2);
            if (bowl == null && FoodIn <= 0) bowl = Toy.NearestBowl(cx, areaBottom, ToyKind.FoodBowl, areaLeft + WinW / 2, areaRight - WinW / 2);
            visitTicks = 0;
            if (bowl == null) return false;
        }
        bool water = bowl.Kind == ToyKind.WaterBowl;
        if (++visitTicks > 25 * 25) // cannot get there: ask again in half a minute
        {
            if (water) WaterIn = 750; else FoodIn = 750;
            bowl = null;
            return false;
        }
        float toBowl = bowl.X - (X + WinW / 2);
        if (Math.Abs(toBowl) < 24)
        {
            bowl.Level--;
            if (water) WaterIn = 1500 + rng.Next(1500); else FoodIn = 2250 + rng.Next(2250); // 1 to 2 minutes, 1.5 to 3 minutes
            bowl = null;
            SetState(State.Sit, 100);
            meal = 100;
            return true;
        }
        FacingLeft = toBowl < 0;
        if (State != State.Walk) SetState(State.Walk, Forever);
        return true;
    }

    // runs to the toy and takes it: a treat gives a heart, a ball a jump
    void Chase(int areaBottom)
    {
        float toToy = Target.X - (X + WinW / 2);
        FacingLeft = toToy < 0;
        if (State != State.Run) SetState(State.Run, Forever);
        if (Math.Abs(toToy) >= 22 || Target.Y < areaBottom - 80) return;
        var kind = Target.Kind;
        Target.Alive = false;
        Target = null;
        if (kind == ToyKind.Treat)
        {
            NameTicks = 90;
            SetState(State.Love, 60);
        }
        else SetState(State.Jump, 21);
    }

    void Animate()
    {
        int delay;
        switch (State)
        {
            case State.Walk: delay = 3; break;
            case State.Run: delay = 2; break;
            case State.Idle: delay = 5; break;
            case State.Blink: delay = 4; break;
            case State.Sit: delay = 6; break;
            case State.Sleep: delay = 8; break;
            case State.Stretch: delay = 6; break;
            case State.Love: delay = 5; break;
            case State.Jump: delay = 3; break;
            case State.Fall: delay = 3; break;
            case State.Land: delay = 4; break;
            default: delay = 3; break;
        }
        Anim = Animations[(int)State]; // same order as State
        if (Ticks % delay == 0 && !(State == State.Drag && stillTicks > 2)) frame++;

        int n = frameCount(Anim);
        if (State == State.Sit || State == State.Stretch || State == State.Fall || State == State.Land || State == State.Love)
            FrameIndex = Math.Min(n - 1, frame); // plays once
        else if (State == State.Sleep)
            FrameIndex = frame < n - 1 ? frame : n - 2 + frame % 2; // ends alternating the last two
        else
            FrameIndex = frame % n;
    }

    void PickNext()
    {
        if (State == State.Stretch || State == State.Land)
        {
            SetState(State.Idle, 60);
            return;
        }
        // chances out of 100 for an average dog: walk, run, idle, blink, sit, sleep, stretch, jump
        int[] w = { (int)Math.Round(30 * Energy), (int)Math.Round(10 * Energy), 15, 8, (int)Math.Round(12 * Sleepiness), (int)Math.Round(10 * Sleepiness), 7, (int)Math.Round(8 * Energy) };
        int total = 0;
        foreach (int x in w) total += x;
        int r = rng.Next(total), k = 0;
        while (r >= w[k]) r -= w[k++];
        FacingLeft = rng.Next(2) == 0;
        switch (k)
        {
            case 0: SetState(State.Walk, 80 + rng.Next(150)); break;
            case 1: SetState(State.Run, 25 + rng.Next(25)); break;
            case 2: SetState(State.Idle, 60 + rng.Next(80)); break;
            case 3: SetState(State.Blink, 24); break;
            case 4: SetState(State.Sit, 80 + rng.Next(100)); break;
            case 5: SetState(State.Sleep, 300 + rng.Next(500)); break;
            case 6: SetState(State.Stretch, 36); break;
            default: SetState(State.Jump, 21); break;
        }
    }
}
