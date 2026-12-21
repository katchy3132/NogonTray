using System;

public sealed class Recovery {
    static readonly int[] Delays = { 5, 15, 60 };
    DateTime? due;
    DateTime? healthySince;
    public int Attempts { get; private set; }
    public bool Pending { get { return due.HasValue; } }

    public void Cancel() {
        due = healthySince = null;
        Attempts = 0;
    }

    public void ObserveHealth(bool ready, DateTime now) {
        if(!ready) { healthySince=null; return; }
        if(!healthySince.HasValue) healthySince=now;
        if(now-healthySince.Value >= TimeSpan.FromMinutes(5)) Attempts=0;
    }

    public int Schedule(DateTime now) {
        healthySince=null;
        if(Attempts>=Delays.Length || Pending) return 0;
        int seconds=Delays[Attempts++];
        due=now.AddSeconds(seconds);
        return seconds;
    }

    public bool TakeDue(DateTime now) {
        if(!due.HasValue || now<due.Value) return false;
        due=null;
        return true;
    }
}
