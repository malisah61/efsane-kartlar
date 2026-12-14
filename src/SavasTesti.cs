using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace EfsaneKartlar;

/// <summary>Yerel, ağsız savaş testi: godot --headless --path . -- --savas-testi</summary>
public static class SavasTesti
{
	static void Dogrula(bool dogru, string hata)
	{
		if (!dogru) throw new InvalidOperationException(hata);
	}

	static List<TakimUyesi> Takim(params string[] ids) => ids.Select(id =>
		id == null ? null : new TakimUyesi(id, 20, 1)).ToList();

	static Savas Kur(string id = "thor", ulong tohum = 71)
		=> new(Takim(id), Takim("tepegoz", null, "umay"), tohum);

	static void OnceOyna(Savas s)
	{
		s.Birimler[0].Hiz = 10000;
		s.Baslat(true);
		Dogrula(s.Bekleyen?.Idx == 0, "Oyuncu sırası beklenmedi");
	}

	static void Motor()
	{
		var s = Kur();
		OnceOyna(s);
		Dogrula(!s.Olaylar.Any(o => o.Tip is "saldiri" or "ulti"), "Oyuncu tıklamadan saldırdı");
		Dogrula(s.GecerliHedefler(false).SequenceEqual(new[] { 5, 7 }), "Ön/arka hedefler");
		Dogrula(!s.HamleYap(new(0, false, 0)), "Müttefik hedefe izin verildi");
		Dogrula(!s.HamleYap(new(5, false, 7)), "Yanlış karakter hamlesi kabul edildi");
		Dogrula(!s.HamleYap(new(0, true, 7)), "Enerji dolmadan ulti kabul edildi");
		Dogrula(s.Hamleler.Count == 0, "Geçersiz seçim savaşı değiştirdi");
		s.Bul(5).Durumlar.Add(new Durum { Tip = "alay", Kalan = 2 });
		Dogrula(s.GecerliHedefler(false).SequenceEqual(new[] { 5 }) && !s.HamleYap(new(0, false, 7)), "Alay atlandı");
		s.Bul(5).Durumlar.Clear();
		s.Bul(0).Enerji = 100;
		Dogrula(s.HamleYap(new(0, false, 7)), "Enerji doluyken normal saldırı seçilemedi");
		Dogrula(s.Olaylar.First(o => o.Tip == "saldiri") is { Kaynak: 0, Hedef: 7 }, "Seçilen arka sıra hedefi vurulmadı");
		Dogrula(!s.Olaylar.Any(o => o.Tip == "ulti" && o.Kaynak == 0), "Elle seçilmeyen güç kullanıldı");
		Dogrula(s.Bul(0).Enerji == 100, "Saklanan güç harcandı");

		s = Kur();
		OnceOyna(s);
		s.Bul(0).Enerji = 100;
		Dogrula(s.HedefGerekli(true) && s.HamleYap(new(0, true, 7)), "Thor özel saldırısı seçilemedi");
		Dogrula(s.Olaylar.First(o => o.Tip == "saldiri") is { Kaynak: 0, Hedef: 7, Metin: "ulti" }, "Thor yanlış hedefe vurdu");
		Dogrula(s.Olaylar.Any(o => o.Tip == "enerji" && o.Hedef == 0 && o.Deger == 0), "Özel güç enerji harcamadı");

		s = Kur("zeus");
		OnceOyna(s);
		s.Bul(0).Enerji = 100;
		Dogrula(!s.HedefGerekli(true) && !s.HamleYap(new(0, true, 5)), "Alan gücü tek hedefle sınırlandı");
		Dogrula(s.HamleYap(new(0, true, -1)), "Alan gücü kullanılamadı");
		Dogrula(s.Olaylar.Where(o => o.Tip == "saldiri" && o.Kaynak == 0).Select(o => o.Hedef).SequenceEqual(new[] { 5, 7 }), "Zeus alan gücü tüm hedefleri vurmadı");

		s = Kur("umay");
		OnceOyna(s);
		s.Bul(0).Enerji = 100;
		s.Bul(0).Can *= 0.5f;
		Dogrula(s.HamleYap(new(0, true, -1)) && s.Olaylar.Any(o => o.Tip == "iyiles" && o.Hedef == 0)
			&& s.Olaylar.Any(o => o.Tip == "kalkan" && o.Hedef == 0), "Destek becerisi müttefiğe uygulanmadı");

		s = Kur();
		s.Bul(0).Hiz = 10000;
		s.Bul(0).Durumlar.Add(new Durum { Tip = "sersem", Kalan = 1 });
		s.Baslat(true);
		Dogrula(s.Olaylar.Any(o => o.Tip == "atla" && o.Kaynak == 0) &&
			(s.Kazanan >= 0 || s.Tur >= 2), "Sersemleme oyuncu hamlesini atlatmadı");
		s = Kur();
		s.Bul(0).Hiz = 10000;
		s.Bul(0).Durumlar.Add(new Durum { Tip = "yanma", Deger = s.Bul(0).MaxCan, Kalan = 1 });
		s.Baslat(true);
		Dogrula(s.Kazanan == 1 && s.Bekleyen == null, "Yanma ile ölen birim için yanlış hamle istendi");
	}

	static IEnumerable<string> Imza(Savas s) => s.Olaylar.Select(o =>
		FormattableString.Invariant($"{o.Tip}:{o.Kaynak}:{o.Hedef}:{o.Deger:R}:{o.KalanCan:R}:{o.KalanKalkan:R}:{o.Metin}"));

	static void TekrarTesti()
	{
		for (ulong tohum = 1; tohum <= 24; tohum++)
		{
			var k = new SavasKaydi
			{
				A = Takim("thor", "medusa", "umay", "asena", "ra"),
				B = Takim("tepegoz", "artemis", "zeus", "odin", "sahmeran"),
				Tohum = tohum, Elle = true,
			};
			var s = k.Kur();
			s.Baslat(true);
			int n = 0;
			while (s.Bekleyen != null && n++ < Savas.MaxTur * 5)
			{
				bool ulti = s.UltiHazir && n % 3 != 0;
				var hedefler = s.GecerliHedefler(ulti);
				var hedef = s.HedefGerekli(ulti) ? hedefler[n % hedefler.Count] : -1;
				Dogrula(s.HamleYap(new(s.Bekleyen.Idx, ulti, hedef)), "Geçerli hamle kabul edilmedi");
			}
			Dogrula(s.Kazanan >= 0 && s.Olaylar.Count(o => o.Tip == "bitis") == 1, "Bitiş kaydı eksik/çift");
			k.Hamleler.AddRange(s.Hamleler);
			var cozulmus = SavasKaydi.Coz(Json.ParseString(Json.Stringify(k.Kodla())).AsGodotDictionary());
			var tekrar = cozulmus.Kur();
			Dogrula(cozulmus.SimuleEt(tekrar) && Imza(s).SequenceEqual(Imza(tekrar)) && s.Kazanan == tekrar.Kazanan, "Elle savaş tekrarı aynı değil");
			var eskiKayit = k.Kodla();
			eskiKayit.Remove("elle"); eskiKayit.Remove("h");
			var eski = SavasKaydi.Coz(eskiKayit);
			var o = eski.Kur();
			var kontrol = eski.Kur(); kontrol.Oyna();
			Dogrula(eski.SimuleEt(o) && Imza(o).SequenceEqual(Imza(kontrol)), "Eski otomatik tekrar bozuldu");
		}
	}

	static async Task Bekle(Node n, Func<bool> kosul, string hata)
	{
		for (int i = 0; i < 800; i++)
		{
			if (kosul()) return;
			await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame);
		}
		throw new InvalidOperationException(hata);
	}

	static void Dokun(Viewport v, Vector2 konum)
	{
		v.PushInput(new InputEventMouseMotion { Position = konum, GlobalPosition = konum }, true);
		v.PushInput(new InputEventMouseButton { Position = konum, GlobalPosition = konum, ButtonIndex = MouseButton.Left, Pressed = true }, true);
		v.PushInput(new InputEventMouseButton { Position = konum, GlobalPosition = konum, ButtonIndex = MouseButton.Left, Pressed = false }, true);
	}

	static async Task Arayuz(Oyun o)
	{
		var s = Kur();
		s.Bul(0).Hiz = 10000;
		s.Bul(0).Enerji = 100;
		var ebeveyn = new Control { Size = new Vector2(720, 1280) };
		o.AddChild(ebeveyn);
		var ekran = new SavasEkrani { S = s, OyuncuKontrolu = true, Baslik = "Savaş testi", Hiz = 3 };
		ebeveyn.AddChild(ekran);
		var normal = (Button)ekran.FindChild("NormalSaldiri", true, false);
		var ulti = (Button)ekran.FindChild("OzelGuc", true, false);
		var hedef = (Button)ekran.FindChild("Hedef7", true, false);
		await Bekle(o, () => !normal.Disabled && !ulti.Disabled, "Savaş ekranı hamleye açılmadı");
		var v = o.GetViewport();
		Dokun(v, ulti.GetGlobalRect().GetCenter());
		await Bekle(o, () => !hedef.Disabled, "Özel güç seçildiğinde hedef portresi açılmadı");
		Dokun(v, hedef.GetGlobalRect().GetCenter());
		await Bekle(o, () => s.Hamleler.Count == 1, "Dokunulan hedef hamleye aktarılmadı");
		Dogrula(s.Hamleler[0] == new SavasHamlesi(0, true, 7), "Arayüz yanlış komutu gönderdi");
		await Bekle(o, () => !normal.Disabled || s.Kazanan >= 0, "Animasyonlardan sonra savaş ilerlemedi");
		if (s.Kazanan < 0)
		{
			Dokun(v, normal.GetGlobalRect().GetCenter());
			await Bekle(o, () => !hedef.Disabled, "Normal saldırıda hedef seçimi açılmadı");
			// Arka sıradaki Umay'ın sahnedeki sprite'ına dokun (kart portresi değil).
			Dokun(v, new Vector2(620, 470));
			await Bekle(o, () => s.Hamleler.Count == 2, "Sahnedeki karaktere dokunarak hedef seçilemedi");
			Dogrula(s.Hamleler[1] == new SavasHamlesi(0, false, 7), "Sahnede yanlış hedef seçildi");
			await Bekle(o, () => !normal.Disabled || s.Kazanan >= 0, "Normal saldırı animasyonundan sonra oyun ilerlemedi");
		}
		await o.ToSignal(o.GetTree().CreateTimer(1.4), SceneTreeTimer.SignalName.Timeout);
		ebeveyn.QueueFree();
		await o.ToSignal(o.GetTree(), SceneTree.SignalName.ProcessFrame);
	}

	public static async Task Calistir(Oyun o)
	{
		try
		{
			Motor();
			TekrarTesti();
			await Arayuz(o);
			GD.Print("SAVAŞ TESTİ GEÇTİ: motor, 24 tekrar ve gerçek sahnede dokunmatik hamle.");
			o.GetTree().Quit();
		}
		catch (Exception e)
		{
			GD.PrintErr("SAVAŞ TESTİ BAŞARISIZ: " + e);
			o.GetTree().Quit(1);
		}
	}
}
