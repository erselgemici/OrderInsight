namespace OrderInsight.Entities
{
    // Not: Rol adlarını her yerde elle yazmak yerine sabit olarak burada tutuyorum (yazım hatası yüzünden yetki kontrolü boşa düşmesin).
    //  - Yönetici: her şeyi yapabilir (kayıt ekleme, güncelleme, silme, kullanıcı yönetimi, yapay zeka analizi üretme)
    //  - İzleyici: sadece görüntüleyebilir (dashboard, istatistikler, tahminler, listeler)
    public static class AppRoles
    {
        public const string Admin = "Yönetici";
        public const string Viewer = "İzleyici";

        public static readonly string[] All = { Admin, Viewer };
    }
}
