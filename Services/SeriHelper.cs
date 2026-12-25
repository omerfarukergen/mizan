namespace Mizan.Services
{
    /// <summary>Bir alışkanlığın arka arkaya yapıldığı günler.</summary>
    public static class SeriHelper
    {
        /// <summary>Bugüne uzanan seri. Bugün henüz işaretlenmediyse dünden sayar, seri akşama kadar bozulmaz.</summary>
        public static int Guncel(IReadOnlySet<DateTime> gunler, DateTime bugun)
        {
            var gun = gunler.Contains(bugun) ? bugun : bugun.AddDays(-1);
            var seri = 0;
            while (gunler.Contains(gun.AddDays(-seri))) seri++;
            return seri;
        }

        public static int EnUzun(IEnumerable<DateTime> gunler)
        {
            int enUzun = 0, seri = 0;
            DateTime? onceki = null;
            foreach (var gun in gunler.Order())
            {
                seri = onceki?.AddDays(1) == gun ? seri + 1 : 1;
                enUzun = Math.Max(enUzun, seri);
                onceki = gun;
            }
            return enUzun;
        }
    }
}
