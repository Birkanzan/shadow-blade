namespace ShadowBlade.Core
{
    public static class TextUtil
    {
        /// <summary>
        /// Türkçe kurallarıyla büyük harf: i → İ, ı → I. Kültür ayarına bağlı değildir;
        /// mobil derlemelerde de aynı sonucu verir.
        /// </summary>
        public static string ToUpperTr(string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;
            return s.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();
        }
    }
}
