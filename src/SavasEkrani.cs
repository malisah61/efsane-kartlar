using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace EfsaneKartlar;

/// <summary>Alt panelde bir kartın küçük durumu: portre, can ve enerji çubuğu.</summary>
public partial class BirimKutu : Control
{
	public Birim B;
	public float Can, MaxCan, Kalkan, Enerji;
	public bool Olu, Aktif, Hedef;

	public override void _Draw()
	{
		if (B == null) return;
		var w = Size.X;
		var t = B.T;
		var sb = new StyleBoxFlat { BgColor = Olu ? new Color("30303a") : Aktif ? Ui.Altin : Veri.NadirlikRenk(t.Nadirlik) };
		sb.SetCornerRadiusAll(8);
		DrawStyleBox(sb, new Rect2(0, 0, w, w));
		var pr = new Rect2(3, 3, w - 6, w - 6);
		var tex = Veri.Portre(t.Id);
		if (tex != null) DrawTextureRect(tex, pr, false, Olu ? new Color(0.25f, 0.25f, 0.28f) : Colors.White);
		DrawCircle(new Vector2(11, 11), 7, Veri.ElementRenk(t.Element));
		if (Hedef) DrawRect(new Rect2(1, 1, w - 2, w - 2), Ui.Altin, false, 5);
		float y = w + 3;
		DrawRect(new Rect2(0, y, w, 9), new Color("0b0d18"));
		if (!Olu)
		{
			float oran = Mathf.Clamp(Can / MaxCan, 0, 1);
			var renk = B.Taraf == 0 ? (oran > 0.5f ? Ui.Yesil : oran > 0.25f ? new Color("e8b33a") : Ui.Kirmizi) : (oran > 0.25f ? new Color("e0603f") : Ui.Kirmizi);
			DrawRect(new Rect2(1, y + 1, (w - 2) * oran, 7), renk);
			if (Kalkan > 0) DrawRect(new Rect2(1, y + 1, (w - 2) * Mathf.Clamp(Kalkan / MaxCan, 0, 1), 3), new Color("bfe6ff"));
			DrawRect(new Rect2(0, y + 11, w, 6), new Color("0b0d18"));
			DrawRect(new Rect2(1, y + 12, (w - 2) * Mathf.Clamp(Enerji / 100f, 0, 1), 4), Enerji >= 100 ? Ui.Altin : new Color("6a8cff"));
		}
	}
}

/// <summary>Sahnedeki tam boy savaşçı: nefes alma, saldırı, vurulma, ölüm animasyonları.</summary>
public partial class Savasci : Node2D
{
	public Birim B;
	public Sprite2D Govde;
	public float Can, MaxCan, Kalkan, Enerji;
	public bool Olu;
	public Vector2 Ev;          // yerindeki konum (ayak noktası)
	public float Boy = 110;     // ekranda görünen boy
	float _faz, _zaman;
	Tween _poz, _parlama;
	public bool Sersem, Aktif, Hedef;

	public int Yon => B.Taraf == 0 ? 1 : -1;   // oyuncu sağa, düşman sola bakar
	public Vector2 Merkez => GlobalPosition + new Vector2(0, -Boy * 0.5f);
	public Vector2 Bas => GlobalPosition + new Vector2(0, -Boy - 8);

	public override void _Ready()
	{
		_faz = (float)GD.RandRange(0, Mathf.Tau);
		var tex = Veri.Beden(B.T.Id);
		Govde = new Sprite2D { Centered = false, TextureFilter = TextureFilterEnum.Nearest };
		if (tex != null)
		{
			Govde.Texture = tex;
			float olcek = Boy / tex.GetHeight();
			Govde.Scale = new Vector2(olcek * Yon, olcek);
			Govde.Offset = new Vector2(-tex.GetWidth() / 2f, -tex.GetHeight());
		}
		AddChild(Govde);
	}

	public override void _Process(double delta)
	{
		_zaman += (float)delta;
		if (!Olu && Govde.Texture != null)
		{
			float olcek = Boy / Govde.Texture.GetHeight();
			float agirlik = B.T.Sinif == "tank" ? 0.017f : 0.028f;
			float nefes = 1f + agirlik * Mathf.Sin(_zaman * (B.T.Sinif == "tank" ? 2.1f : 3.1f) + _faz);
			Govde.Scale = new Vector2(olcek * Yon * (2f - nefes), olcek * nefes);
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		// gölge
		DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.3f));
		DrawCircle(Vector2.Zero, Boy * 0.32f, new Color(0, 0, 0, Olu ? 0.15f : 0.35f));
		if (!Olu && (Aktif || Hedef))
			DrawArc(Vector2.Zero, Boy * 0.34f, 0, Mathf.Tau, 48, Hedef ? new Color("ffb55c") : Ui.Altin, 4, true);
		DrawSetTransform(Vector2.Zero, 0, Vector2.One);
		if (Olu) return;
		// can çubuğu başın üstünde
		float w = 64, y = -Boy - 18;
		DrawRect(new Rect2(-w / 2 - 1, y - 1, w + 2, 9), new Color(0, 0, 0, 0.75f));
		float oran = Mathf.Clamp(Can / MaxCan, 0, 1);
		DrawRect(new Rect2(-w / 2, y, w * oran, 7), B.Taraf == 0 ? Ui.Yesil : new Color("e5533b"));
		if (Kalkan > 0) DrawRect(new Rect2(-w / 2, y, w * Mathf.Clamp(Kalkan / MaxCan, 0, 1), 3), new Color("cfeeff"));
		DrawRect(new Rect2(-w / 2, y + 8, w * Mathf.Clamp(Enerji / 100f, 0, 1), 3), Enerji >= 100 ? Ui.Altin : new Color("7aa0ff"));
		if (Sersem)
			for (int i = 0; i < 3; i++)
			{
				float a = _zaman * 4 + i * Mathf.Tau / 3;
				Ui.Yildiz(this, new Vector2(Mathf.Cos(a) * 20, y - 12 + Mathf.Sin(a) * 5), 5, Ui.Altin);
			}
	}

	public void Parla(Color c, float sure)
	{
		_parlama?.Kill();
		Govde.Modulate = c;
		_parlama = CreateTween();
		_parlama.TweenProperty(Govde, "modulate", Colors.White, sure);
	}

	// Sprite'ın ayak ekseni etrafında hazırlık, darbe ve toparlanma pozu.
	public void Poz(float aci, Vector2 kayma, float giris, float donus)
	{
		if (Olu) return;
		_poz?.Kill();
		_poz = CreateTween();
		_poz.TweenProperty(Govde, "rotation", aci * Yon, giris).SetTrans(Tween.TransitionType.Quad);
		_poz.Parallel().TweenProperty(Govde, "position", new Vector2(kayma.X * Yon, kayma.Y), giris);
		_poz.TweenProperty(Govde, "rotation", 0f, donus).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		_poz.Parallel().TweenProperty(Govde, "position", Vector2.Zero, donus);
	}

	public void Geri(float hiz)
	{
		Poz(-0.16f, new Vector2(-12, -4), 0.06f / hiz, 0.17f / hiz);
	}

	public void Dus(float hiz)
	{
		Olu = true;
		_poz?.Kill();
		_parlama?.Kill();
		Govde.Modulate = Colors.White;
		var tw = CreateTween().SetParallel();
		tw.TweenProperty(Govde, "rotation", -Yon * 1.45f, 0.35f / hiz).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
		tw.TweenProperty(Govde, "position", new Vector2(-Yon * 20, -6), 0.35f / hiz);
		tw.TweenProperty(this, "modulate", new Color(0.55f, 0.55f, 0.6f, 0.45f), 0.6f / hiz);
	}
}

/// <summary>Savaş simülasyonunun olay kaydını tam boy karakterler, arka plan ve efektlerle oynatır.</summary>
public partial class SavasEkrani : Control
{
	public Savas S;
	public string Baslik = "";
	public string Arka = "turk";   // assets/arka/<ad>.png
	public bool Boss;
	public Action<bool> Bitti;
	public float Hiz = 1f;
	public bool Atla;
	public bool OyuncuKontrolu;

	const float SahneUst = 70, SahneBoy = 730;
	readonly Dictionary<int, Savasci> _savascilar = new();
	readonly Dictionary<int, BirimKutu> _kutular = new();
	Node2D _sahne, _efekt;
	Label _turEtiket, _ultiEtiket;
	bool _ultiYakinYapildi;
	Label _komut, _siraEtiket;
	Tween _sarsinti;
	Button _normal, _ulti;
	readonly Dictionary<int, Button> _hedefDugmeleri = new();
	readonly HashSet<int> _hedefler = new();
	TaskCompletionSource<bool> _hamleBekle;
	bool? _ultiSecimi;

	public override void _ExitTree()
	{
		var bekleyen = _hamleBekle;
		_hamleBekle = null;
		bekleyen?.TrySetResult(false);
	}

	public override void _Ready()
	{
		Size = GetParent<Control>().Size;
		MouseFilter = MouseFilterEnum.Stop;
		ClipContents = true;

		// sahne: arka plan + savaşçılar
		_sahne = new Node2D { Position = new Vector2(0, SahneUst) };
		AddChild(_sahne);
		var arka = GD.Load<Texture2D>($"res://assets/arka/{Arka}.png");
		if (arka != null)
		{
			float olc = Mathf.Max(720f / arka.GetWidth(), SahneBoy / arka.GetHeight());
			_sahne.AddChild(new Sprite2D
			{
				Texture = arka, Centered = false, Scale = new Vector2(olc, olc), TextureFilter = TextureFilterEnum.Linear,   // ayrıntılı (piksel olmayan) arka planlar
				Position = new Vector2((720 - arka.GetWidth() * olc) / 2, 0),
			});
		}
		// sahnenin alt kenarına koyu geçiş
		var gecis = new ColorRect { Color = new Color(0, 0, 0, 0.0f), Size = new Vector2(720, SahneBoy), MouseFilter = MouseFilterEnum.Ignore };
		_sahne.AddChild(gecis);

		foreach (var b in S.Birimler.OrderBy(b => Konum(b).Y))
		{
			var s = new Savasci
			{
				B = b, Can = b.MaxCan, MaxCan = b.MaxCan, Enerji = b.Enerji,
				Boy = (b.T.Sinif == "tank" ? 172 : 152) + (b.T.Nadirlik == "efsanevi" ? 12 : 0),
			};
			s.Ev = Konum(b);
			s.Position = s.Ev;
			_savascilar[b.Idx] = s;
			_sahne.AddChild(s);
		}
		_efekt = new Node2D();
		_sahne.AddChild(_efekt);

		// üst şerit
		var ust = new ColorRect { Color = new Color("0b0e1c"), Size = new Vector2(720, SahneUst) };
		AddChild(ust);
		var baslik = Ui.Etiket(Baslik, 26, Ui.Altin);
		baslik.Position = new Vector2(16, 16); baslik.Size = new Vector2(480, 40);
		AddChild(baslik);
		_turEtiket = Ui.Etiket("Tur 1", 24, Colors.White, HorizontalAlignment.Right);
		_turEtiket.Position = new Vector2(500, 16); _turEtiket.Size = new Vector2(204, 40);
		AddChild(_turEtiket);

		_ultiEtiket = Ui.Etiket("", 32, Ui.Altin, HorizontalAlignment.Center);
		_ultiEtiket.AddThemeConstantOverride("outline_size", 8);
		_ultiEtiket.Position = new Vector2(0, SahneUst + 20); _ultiEtiket.Size = new Vector2(720, 50);
		AddChild(_ultiEtiket);

		// alt panel: iki sıra durum kutusu
		var panel = new ColorRect { Color = new Color("10142a"), Position = new Vector2(0, SahneUst + SahneBoy), Size = new Vector2(720, Size.Y - SahneUst - SahneBoy) };
		AddChild(panel);
		AddChild(new ColorRect { Color = new Color("2a3259"), Position = new Vector2(0, SahneUst + SahneBoy), Size = new Vector2(720, 3) });
		for (int taraf = 1; taraf >= 0; taraf--)
		{
			var et = Ui.Etiket(taraf == 0 ? "Takımın" : "Düşman", 18, taraf == 0 ? Ui.Yesil : Ui.Kirmizi);
			float y = SahneUst + SahneBoy + 14 + (1 - taraf) * (OyuncuKontrolu ? 145 : 168);
			et.Position = new Vector2(16, y); et.Size = new Vector2(120, 24);
			AddChild(et);
			foreach (var b in S.Birimler.Where(b => b.Taraf == taraf))
			{
				var k = new BirimKutu { B = b, Can = b.MaxCan, MaxCan = b.MaxCan, Enerji = b.Enerji };
				k.Size = new Vector2(108, 130);
				k.Position = new Vector2(104 + b.Konum * 122, y);
				_kutular[b.Idx] = k;
				k.MouseFilter = MouseFilterEnum.Ignore;
				AddChild(k);
				if (OyuncuKontrolu)
				{
					int hedef = b.Idx;
					var hedefDugme = new Button
					{
						Flat = true, Disabled = true, Position = k.Position, Size = k.Size, FocusMode = FocusModeEnum.None,
						MouseFilter = MouseFilterEnum.Ignore, TooltipText = b.T.Ad,
					};
					hedefDugme.Name = $"Hedef{hedef}";
					hedefDugme.Pressed += () => HedefSec(hedef);
					_hedefDugmeleri[hedef] = hedefDugme;
					AddChild(hedefDugme);
				}
			}
		}

		var alt = Ui.Yatay(12);
		alt.Position = new Vector2(16, Size.Y - 88);
		alt.Size = new Vector2(688, 70);
		AddChild(alt);
		Button hizB = null;
		hizB = Ui.Dugme("Hız 1x", () => { Hiz = Hiz >= 3 ? 1 : Hiz + 1; hizB.Text = $"Hız {Hiz:0}x"; }, new Color("444c78"));
		alt.AddChild(Ui.Genis(hizB, OyuncuKontrolu ? 0.55f : 1f));
		if (OyuncuKontrolu)
		{
			_siraEtiket = Ui.Etiket("", 18, Colors.White, HorizontalAlignment.Center);
			_siraEtiket.Position = new Vector2(8, SahneUst + 9);
			_siraEtiket.Size = new Vector2(704, 31);
			_siraEtiket.AddThemeConstantOverride("outline_size", 5);
			_siraEtiket.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(_siraEtiket);
			_komut = Ui.Etiket("", 21, Colors.White, HorizontalAlignment.Center);
			_komut.Position = new Vector2(8, Size.Y - 151);
			_komut.Size = new Vector2(704, 53);
			_komut.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(_komut);
			_normal = Ui.Dugme("Normal Saldırı", () => HamleSec(false), new Color("2f6f7a"), 21, 64);
			_ulti = Ui.Dugme("Özel Güç", () => HamleSec(true), new Color("79528d"), 21, 64);
			_normal.Name = "NormalSaldiri";
			_ulti.Name = "OzelGuc";
			alt.AddChild(Ui.Genis(_normal, 1.15f));
			alt.AddChild(Ui.Genis(_ulti, 1.15f));
			KomutYenile();
			S.Baslat(true);
		}
		else alt.AddChild(Ui.Genis(Ui.Dugme("Atla", () => Atla = true, new Color("6a4c8a"))));

		Ses.Muzik(Boss ? "boss" : Arka switch { "yunan" or "japon" => "savas3", "iskandinav" or "cin" => "savas2", _ => "savas1" });
		Ses.Konus("anons_basla");
		_ = Oynat();
	}

	public override void _GuiInput(InputEvent e)
	{
		if (_hedefler.Count == 0 || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } m) return;
		var noktasi = m.Position - _sahne.Position;
		var secim = _hedefler.Select(i => _savascilar[i])
			.Where(s => new Rect2(s.Position + new Vector2(-s.Boy * 0.42f, -s.Boy), new Vector2(s.Boy * 0.84f, s.Boy + 14)).HasPoint(noktasi))
			.OrderBy(s => (s.Position - new Vector2(0, s.Boy * 0.5f)).DistanceSquaredTo(noktasi)).FirstOrDefault();
		if (secim == null) return;
		AcceptEvent();
		HedefSec(secim.B.Idx);
	}

	void KomutYenile()
	{
		var b = _hamleBekle == null ? null : S.Bekleyen;
		_hedefler.Clear();
		if (b != null && _ultiSecimi.HasValue)
			_hedefler.UnionWith(S.GecerliHedefler(_ultiSecimi.Value));
		foreach (var (idx, k) in _kutular)
		{
			k.Aktif = b?.Idx == idx;
			k.Hedef = _hedefler.Contains(idx);
			k.QueueRedraw();
			var s = _savascilar[idx];
			s.Aktif = k.Aktif; s.Hedef = k.Hedef;
			_hedefDugmeleri[idx].Disabled = !k.Hedef;
			_hedefDugmeleri[idx].MouseFilter = k.Hedef ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
		}
		_normal.Disabled = b == null;
		_ulti.Disabled = b == null || !S.UltiHazir;
		_normal.Text = _ultiSecimi == false ? "Hedefi seç" : "Normal Saldırı";
		_ulti.Text = b == null ? "Özel Güç" : S.UltiHazir ? (_ultiSecimi == true ? "Hedefi seç" : "Özel Güç • Hazır") : $"Özel Güç • %{b.Enerji:0}";
		_komut.Text = b == null ? "Hamleler oynatılıyor…" :
			_ultiSecimi.HasValue ? $"{b.T.Ad} • {(_ultiSecimi == true ? b.T.UltiAd : "Normal saldırı")}\nParlayan düşmana dokun" :
			$"Sıra sende: {b.T.Ad}" + (S.UltiHazir ? $"\nÖzel güç: {b.T.UltiAd}" : "\nHamleni seç");
		_siraEtiket.Text = b == null ? "" :
			"Sıra: " + string.Join("  ›  ", new[] { b.T.Ad }.Concat(S.Siradakiler.Take(2).Select(x => x.T.Ad)));
		if (b != null) _ulti.TooltipText = Veri.UltiAciklama(b.T);
	}

	void HamleSec(bool ulti)
	{
		if (_hamleBekle == null || S.Bekleyen == null || (ulti && !S.UltiHazir)) return;
		if (!S.HedefGerekli(ulti)) { HamleGonder(ulti, -1); return; }
		_ultiSecimi = _ultiSecimi == ulti ? null : ulti;
		KomutYenile();
	}

	void HedefSec(int hedef)
	{
		if (_ultiSecimi.HasValue && _hedefler.Contains(hedef)) HamleGonder(_ultiSecimi.Value, hedef);
	}

	void HamleGonder(bool ulti, int hedef)
	{
		if (_hamleBekle == null || S.Bekleyen is not Birim b ||
			!S.HamleYap(new SavasHamlesi(b.Idx, ulti, hedef))) return;
		var eski = _hamleBekle;
		_hamleBekle = null;
		_ultiSecimi = null;
		KomutYenile();
		eski.TrySetResult(true);
	}

	/// <summary>Oyuncu solda, düşman sağda. Ön sıra (0-1) ortaya yakın, arka sıra (2-4) kenarda.</summary>
	static Vector2 Konum(Birim b)
	{
		bool on = b.Konum < 2;
		float x = on ? 262 : 100;
		float y = on ? (b.Konum == 0 ? 548 : 672) : 472 + (b.Konum - 2) * 112;
		if (b.Taraf == 1) x = 720 - x;
		return new Vector2(x, y);
	}

	void SahneyiSars(float guc, float sure)
	{
		_sarsinti?.Kill();
		_sahne.Position = new Vector2(0, SahneUst);
		_sarsinti = Efekt.Sarsinti(_sahne, guc, sure / Hiz);
	}

	float Sure(float s) => Atla ? 0 : s / Hiz;

	async Task Bekle(float s)
	{
		float t = Sure(s);
		if (t <= 0.001f) return;
		await ToSignal(GetTree().CreateTimer(t), SceneTreeTimer.SignalName.Timeout);
	}

	void Guncelle(int idx, float can, float kalkan)
	{
		var s = _savascilar[idx]; s.Can = can; s.Kalkan = kalkan;
		var k = _kutular[idx]; k.Can = can; k.Kalkan = kalkan; k.QueueRedraw();
	}

	public void OnizlemeUlti() { var b = S.Birimler.FirstOrDefault(x => x.Taraf == 0); if (b != null) UltiYakinPlan(b, b.T.UltiAd); }

	/// <summary>Ulti yakın planı: ekranı boydan kesen şeritte kartın portresi ve ulti adı kayarak girer.</summary>
	void UltiYakinPlan(Birim b, string ultiAd)
	{
		bool biz = b.Taraf == 0;
		var renk = Efekt.ElementRengi(b.T.Element);
		var kok = new Control { Position = new Vector2(0, SahneUst + 150), Size = new Vector2(720, 170), MouseFilter = MouseFilterEnum.Ignore, ZIndex = 20 };
		AddChild(kok);
		kok.AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.72f), Size = new Vector2(720, 170), MouseFilter = MouseFilterEnum.Ignore });
		kok.AddChild(new ColorRect { Color = renk, Size = new Vector2(720, 5), MouseFilter = MouseFilterEnum.Ignore });
		kok.AddChild(new ColorRect { Color = renk, Position = new Vector2(0, 165), Size = new Vector2(720, 5), MouseFilter = MouseFilterEnum.Ignore });
		// kayan içerik: portre + yazılar
		var ic = new Control { Size = new Vector2(720, 170), MouseFilter = MouseFilterEnum.Ignore };
		kok.AddChild(ic);
		var portre = new TextureRect
		{
			Texture = Veri.Portre(b.T.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
			TextureFilter = TextureFilterEnum.Nearest, Size = new Vector2(150, 150), Position = new Vector2(biz ? 30 : 540, 10),
			FlipH = !biz, MouseFilter = MouseFilterEnum.Ignore,
		};
		ic.AddChild(portre);
		var ad = Ui.Etiket(b.T.Ad, 24, biz ? Ui.Yesil : Ui.Kirmizi, biz ? HorizontalAlignment.Left : HorizontalAlignment.Right);
		ad.Position = new Vector2(biz ? 200 : 20, 34); ad.Size = new Vector2(500, 34);
		ic.AddChild(ad);
		var ul = Ui.Etiket(ultiAd + "!", 40, Ui.Altin, biz ? HorizontalAlignment.Left : HorizontalAlignment.Right);
		ul.AddThemeConstantOverride("outline_size", 8);
		ul.AddThemeColorOverride("font_outline_color", Colors.Black);
		ul.Position = new Vector2(biz ? 200 : 20, 72); ul.Size = new Vector2(500, 56);
		ic.AddChild(ul);
		ic.Position = new Vector2(biz ? -720 : 720, 0);
		kok.Modulate = new Color(1, 1, 1, 0);
		var tw = kok.CreateTween();
		tw.TweenProperty(kok, "modulate:a", 1f, 0.1f / Hiz);
		tw.Parallel().TweenProperty(ic, "position:x", 0f, 0.18f / Hiz).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		tw.TweenProperty(ic, "position:x", biz ? 24f : -24f, 0.5f / Hiz);
		tw.TweenProperty(kok, "modulate:a", 0f, 0.2f / Hiz);
		tw.TweenCallback(Callable.From(kok.QueueFree));
	}

	enum Profil { Kesik, Agir, Pence, Ok, Buyu }

	static Profil Animasyon(Birim b) => b.T.Id switch
	{
		"artemis" or "apollon" or "akinci" or "amazon" => Profil.Ok,
		"asena" or "fenrir" or "kerberos" or "bastet" or "sekhmet" or "akrep" => Profil.Pence,
		"thor" or "ymir" or "minotor" or "herakles" or "tepegoz" => Profil.Agir,
		_ => b.T.Sinif switch { "tank" => Profil.Agir, "savasci" => Profil.Kesik, _ => Profil.Buyu },
	};

	static bool Yakin(Profil p) => p is Profil.Kesik or Profil.Agir or Profil.Pence;
	static bool Yildirimli(Birim b) => b.T.Id is "zeus" or "thor" or "raijin";

	static Color ImzaRengi(Birim b) => b.T.Id switch
	{
		"medusa" => new Color("b9d39b"), "anubis" or "hades" => new Color("ad87ef"),
		"artemis" => new Color("c8dcff"), "ra" or "amaterasu" => new Color("ffd56c"),
		"sahmeran" => new Color("9bd84e"), "odin" => new Color("91e8ef"),
		"zeus" or "thor" or "raijin" => new Color("bfe4ff"),
		_ => Efekt.ElementRengi(b.T.Element),
	};

	void Imza(Savasci s, Savasci h, Color renk)
	{
		var merkez = h.Position + new Vector2(0, -h.Boy * 0.48f);
		switch (s.B.T.Id)
		{
			case "ra": case "amaterasu":
				Efekt.Halka(_efekt, merkez, renk, 6, 84, 0.34f / Hiz, 8);
				Efekt.Patlama(_efekt, merkez, renk, 20, 190, 7, 0.42f, 80);
				break;
			case "odin":
				Efekt.Rune(_efekt, merkez, renk, 0.5f / Hiz, 6);
				break;
			case "medusa":
				Efekt.Rune(_efekt, merkez, renk, 0.42f / Hiz, 4);
				h.Parla(new Color("a9b3a0"), 0.4f / Hiz);
				break;
			case "anubis": case "hades":
				Efekt.Rune(_efekt, merkez, renk, 0.48f / Hiz, 3);
				Efekt.Yukselen(_efekt, h.Position, renk, 13, 24);
				break;
			case "sahmeran":
				Efekt.Patlama(_efekt, merkez, renk, 15, 100, 9, 0.55f, -35);
				break;
		}
	}

	async Task Oynat()
	{
		await Bekle(0.6f);
		int i = 0;
		while (IsInsideTree())
		{
			if (i >= S.Olaylar.Count)
			{
				if (!OyuncuKontrolu || S.Bekleyen == null) return;
				_hamleBekle = new TaskCompletionSource<bool>();
				KomutYenile();
				if (!await _hamleBekle.Task) return;
				continue;
			}
			var o = S.Olaylar[i++];
			if (Atla) { HizliUygula(o); if (o.Tip == "bitis") { Ses.Efekt(o.Deger == 0 ? "zafer" : "yenilgi", 0, 1, 0); Ses.Konus(o.Deger == 0 ? "anons_zafer" : "anons_yenilgi"); Bitti?.Invoke(o.Deger == 0); return; } continue; }
			switch (o.Tip)
			{
				case "tur":
					_turEtiket.Text = $"Tur {o.Deger:0}/{Savas.MaxTur}";
					await Bekle(0.15f);
					break;

				case "ulti":
				{
					var s = _savascilar[o.Kaynak];
					_ultiYakinYapildi = false;
					Ses.Konus(s.B.T.Id);
					Ses.Efekt("buyu", -4, 0.7f);
					if (!OyuncuKontrolu)
						foreach (var k in _kutular.Values) { k.Aktif = k.B.Idx == o.Kaynak; k.QueueRedraw(); }
					bool yakinPlan = Hiz < 3 && !Atla;
					if (yakinPlan) UltiYakinPlan(s.B, o.Metin);
					_ultiEtiket.Text = yakinPlan ? "" : $"{s.B.T.Ad}: {o.Metin}!";
					_ultiEtiket.Modulate = Colors.White;
					var tw = CreateTween();
					tw.TweenInterval(1.1f / Hiz);
					tw.TweenProperty(_ultiEtiket, "modulate:a", 0f, 0.3f / Hiz);
					var renk = ImzaRengi(s.B);
					s.Poz(-0.14f, new Vector2(-5, -13), 0.17f / Hiz, 0.2f / Hiz);
					s.Parla(new Color(2.2f, 2.0f, 1.4f), 0.5f / Hiz);
					Efekt.Yukselen(_efekt, s.Position + new Vector2(0, -10), renk, 26, 30);
					Efekt.Halka(_efekt, s.Position + new Vector2(0, -s.Boy * 0.5f), renk, 10, 90, 0.5f / Hiz, 4);
					var st = s.CreateTween();
					st.TweenProperty(s, "position", s.Ev + new Vector2(0, -16), 0.15f / Hiz);
					st.TweenProperty(s, "position", s.Ev, 0.15f / Hiz);
					await Bekle(yakinPlan ? 0.8f : 0.45f);
					break;
				}

				case "saldiri":
				{
					var s = _savascilar[o.Kaynak]; var h = _savascilar[o.Hedef];
					bool ulti = o.Metin == "ulti";
					var profil = Animasyon(s.B);
					var renk = ulti ? ImzaRengi(s.B) : Efekt.ElementRengi(s.B.T.Element);
					if (ulti && Yildirimli(s.B))
					{
						s.Poz(0.14f, new Vector2(8, -8), 0.11f / Hiz, 0.2f / Hiz);
						Efekt.Yildirim(_efekt, h.Position + new Vector2(0, -h.Boy * 0.4f), renk);
						Ses.Efekt("yildirim", 0, 1, 0.15f);
						SahneyiSars(6, 0.2f);
						await Bekle(0.12f);
					}
					else if (Yakin(profil) && (!ulti || !_ultiYakinYapildi))
					{
						if (ulti) _ultiYakinYapildi = true;
						await Hucum(s, h, renk, profil, ulti);
					}
					else if (Yakin(profil))
					{
						Efekt.Kesik(_efekt, h.Position + new Vector2(0, -h.Boy * 0.5f), renk, s.Yon > 0);
						Imza(s, h, renk);
						Ses.Efekt("kilic", -3, 1.1f);
						await Bekle(0.08f);
					}
					else
					{
						bool ok = profil == Profil.Ok;
						s.Poz(ok ? -0.12f : 0.09f, new Vector2(ok ? -9 : 5, ok ? 0 : -10), 0.1f / Hiz, 0.15f / Hiz);
						s.Parla(new Color(1.6f, 1.6f, 1.6f), 0.2f / Hiz);
						var bas = s.Position + new Vector2(s.Yon * 24, -s.Boy * 0.6f);
						var son = h.Position + new Vector2(0, -h.Boy * 0.5f);
						if (!ok) Efekt.Halka(_efekt, bas, renk, 5, 26, 0.2f / Hiz, 3);
						await Bekle(ok ? 0.11f : 0.08f);
						Ses.Efekt("buyu", ulti ? 0 : -5, ok ? 1.5f : 1f);
						await Efekt.Mermi(_efekt, bas, son, renk, Sure(ulti ? 0.22f : 0.3f), ulti ? 12 : 8, ok);
						Efekt.Patlama(_efekt, son, renk, ulti ? 24 : 12, ulti ? 260 : 150, ulti ? 8 : 5, 0.4f, 250);
						if (ulti) Imza(s, h, renk);
						Ses.Efekt(Ses.ElementEfekti(s.B.T.Element), ulti ? 0 : -7, 1, 0.1f);
					}
					break;
				}

				case "hasar":
				{
					var h = _savascilar[o.Hedef];
					Guncelle(o.Hedef, o.KalanCan, o.KalanKalkan);
					if (o.Metin == "yanma")
					{
						Efekt.Yukselen(_efekt, h.Position, new Color("ff8a2a"), 12, 20);
						h.Parla(new Color(1.8f, 0.9f, 0.6f), 0.25f / Hiz);
					}
					else
					{
						h.Parla(new Color(3, 3, 3), 0.18f / Hiz);
						h.Geri(Hiz);
						var kaynak = o.Kaynak >= 0 ? _savascilar[o.Kaynak] : null;
						var renk = kaynak != null ? Efekt.ElementRengi(kaynak.B.T.Element) : Colors.White;
						Efekt.Patlama(_efekt, h.Position + new Vector2(0, -h.Boy * 0.5f), renk.Lerp(Colors.White, 0.3f), o.Kritik ? 22 : 10, 200, 5, 0.35f, 400,
							80, new Vector2(kaynak != null ? kaynak.Yon : 1, -0.4f));
						if (o.Kritik) { SahneyiSars(9, 0.22f); Ses.Efekt("kritik", 0, 1, 0.1f); }
					}
					var yr = o.Metin == "yanma" ? new Color("ff9a3a") : o.Kritik ? Ui.Altin : o.Ustunluk > 0 ? new Color("ff7b7b") : Colors.White;
					Yazi(h, $"-{o.Deger:0}" + (o.Kritik ? "!" : ""), yr, o.Kritik ? 38 : 28);
					await Bekle(0.2f);
					break;
				}

				case "can_guncelle":
					Guncelle(o.Hedef, o.KalanCan, o.KalanKalkan);
					break;

				case "iyiles":
				{
					var h = _savascilar[o.Hedef];
					Guncelle(o.Hedef, o.KalanCan, o.KalanKalkan);
					Efekt.Yukselen(_efekt, h.Position, Ui.Yesil, 18, 26);
					Ses.Efekt("iyiles", -3, 1, 0.25f);
					h.Parla(new Color(1.2f, 2f, 1.2f), 0.3f / Hiz);
					Yazi(h, $"+{o.Deger:0}", Ui.Yesil, 26);
					await Bekle(0.12f);
					break;
				}

				case "kalkan":
				{
					var h = _savascilar[o.Hedef];
					Guncelle(o.Hedef, o.KalanCan, o.KalanKalkan);
					Efekt.Halka(_efekt, h.Position + new Vector2(0, -h.Boy * 0.5f), new Color("9fdcff"), h.Boy * 0.3f, h.Boy * 0.62f, 0.5f / Hiz, 6);
					Ses.Efekt("kalkan", -4, 1, 0.2f);
					Yazi(h, "Kalkan", new Color("9fdcff"), 22);
					await Bekle(0.12f);
					break;
				}

				case "durum":
				{
					if (o.Hedef < 0) { _ultiEtiket.Text = o.Metin; _ultiEtiket.Modulate = Colors.White; await Bekle(0.8f); break; }
					var h = _savascilar[o.Hedef];
					var merkez = h.Position + new Vector2(0, -h.Boy * 0.5f);
					switch (o.Metin)
					{
						case "Sersem": Ses.Efekt("sersem", -4, 1, 0.2f); h.Sersem = true; Efekt.Halka(_efekt, h.Position + new Vector2(0, -h.Boy), Ui.Altin, 4, 34, 0.4f / Hiz, 3); break;
						case "Yanma": Efekt.Yukselen(_efekt, h.Position, new Color("ff6a1a"), 16, 22); break;
						case "Zehir": Efekt.Yukselen(_efekt, h.Position, new Color("8be04a"), 16, 22); break;
						case "Alay!": Efekt.Halka(_efekt, merkez, new Color("ff5a4a"), 20, 110, 0.5f / Hiz, 5); break;
						default:
							if (o.Metin.StartsWith("Saldırı")) Efekt.Yukselen(_efekt, h.Position, Ui.Altin, 14, 26);
							else if (o.Metin.StartsWith("Savunma")) Efekt.Patlama(_efekt, merkez, new Color("b06aff"), 12, 120, 5, 0.6f, 300);
							break;
					}
					Yazi(h, o.Metin, new Color("e7c4ff"), 20);
					await Bekle(0.1f);
					break;
				}

				case "atla":
					_savascilar[o.Kaynak].Sersem = true;
					Yazi(_savascilar[o.Kaynak], o.Metin, Ui.Altin, 24);
					await Bekle(0.35f);
					_savascilar[o.Kaynak].Sersem = false;
					break;

				case "enerji":
					_savascilar[o.Hedef].Enerji = o.Deger;
					_kutular[o.Hedef].Enerji = o.Deger;
					_kutular[o.Hedef].QueueRedraw();
					break;

				case "olum":
				{
					var h = _savascilar[o.Hedef];
					h.Can = 0; h.Sersem = false;
					Ses.Olum(h.B.T.Id);
					h.Dus(Hiz);
					_kutular[o.Hedef].Olu = true; _kutular[o.Hedef].QueueRedraw();
					Efekt.Patlama(_efekt, h.Position, new Color("c8b89a"), 16, 120, 6, 0.6f, 80, 70);
					await Bekle(0.3f);
					break;
				}

				case "bitis":
					Ses.Efekt(o.Deger == 0 ? "zafer" : "yenilgi", 0, 1, 0);
					Ses.Konus(o.Deger == 0 ? "anons_zafer" : "anons_yenilgi");
					await Bekle(1.2f);
					Bitti?.Invoke(o.Deger == 0);
					return;
			}
		}
	}

	/// <summary>Yakın profiller: kılıç atılımı, sıçrayan pençe veya ağır yere iniş.</summary>
	async Task Hucum(Savasci s, Savasci h, Color renk, Profil profil, bool ulti)
	{
		bool agir = profil == Profil.Agir, pence = profil == Profil.Pence;
		var ayak = h.Position + new Vector2(-s.Yon * 62, 4);
		var merkez = h.Position + new Vector2(-s.Yon * 10, -h.Boy * 0.55f);
		s.ZIndex = 8;
		s.Poz(-0.2f, new Vector2(-6, 4), 0.08f / Hiz, 0.12f / Hiz);
		var tw = s.CreateTween();
		tw.TweenProperty(s, "position", s.Ev + new Vector2(-s.Yon * 12, 3), 0.075f / Hiz);
		if (pence || agir)
			tw.TweenProperty(s, "position", s.Ev.Lerp(ayak, 0.58f) + new Vector2(0, agir ? -70 : -44), 0.11f / Hiz).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		tw.TweenProperty(s, "position", ayak, (pence || agir ? 0.1f : 0.15f) / Hiz).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		await ToSignal(tw, Tween.SignalName.Finished);

		s.Poz(agir ? 0.29f : 0.39f, new Vector2(14, agir ? 6 : -4), 0.055f / Hiz, 0.14f / Hiz);
		if (agir)
		{
			Efekt.Halka(_efekt, h.Position, renk, 12, ulti ? 102 : 68, 0.26f / Hiz, 7);
			Efekt.Patlama(_efekt, h.Position, renk, 17, 180, 6, 0.34f, 410);
			SahneyiSars(ulti ? 9 : 5, 0.17f);
		}
		else
		{
			Efekt.Kesik(_efekt, merkez, renk, s.Yon > 0);
			if (pence)
			{
				Efekt.Kesik(_efekt, merkez + new Vector2(-s.Yon * 15, 12), renk.Lightened(0.28f), s.Yon > 0);
				Efekt.Kesik(_efekt, merkez + new Vector2(s.Yon * 14, -12), renk, s.Yon > 0);
			}
		}
		if (ulti) Imza(s, h, renk);
		Ses.Efekt(agir ? "darbe" : "kilic", -2, pence ? 1.2f : 1f, 0.05f);
		// Hasar olayı hemen oynayabilir; dönüş tween'i bağımsız ama sonraki hamleden önce biter.
		var don = s.CreateTween();
		don.TweenProperty(s, "position", s.Ev, 0.17f / Hiz).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		don.TweenCallback(Callable.From(() => s.ZIndex = 0));
	}

	/// <summary>"Atla" basılınca olayları animasyonsuz uygular.</summary>
	void HizliUygula(Olay o)
	{
		switch (o.Tip)
		{
			case "hasar": case "iyiles": case "kalkan": case "can_guncelle": Guncelle(o.Hedef, o.KalanCan, o.KalanKalkan); break;
			case "enerji": _savascilar[o.Hedef].Enerji = o.Deger; _kutular[o.Hedef].Enerji = o.Deger; _kutular[o.Hedef].QueueRedraw(); break;
			case "olum":
				var h = _savascilar[o.Hedef];
				if (!h.Olu) { h.Can = 0; h.Dus(8); _kutular[o.Hedef].Olu = true; _kutular[o.Hedef].QueueRedraw(); }
				break;
		}
	}

	void Yazi(Savasci s, string metin, Color renk, int boyut)
	{
		if (Atla) return;
		var l = Ui.Etiket(metin, boyut, renk, HorizontalAlignment.Center);
		l.AddThemeConstantOverride("outline_size", 7);
		l.Size = new Vector2(220, 44);
		l.Position = s.Position + new Vector2(-110, -s.Boy - 60 - GD.Randf() * 20) + new Vector2(0, SahneUst);
		l.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(l);
		var tw = CreateTween().SetParallel();
		tw.TweenProperty(l, "position:y", l.Position.Y - 60, 0.8f / Hiz);
		tw.TweenProperty(l, "modulate:a", 0f, 0.8f / Hiz).SetDelay(0.35f / Hiz);
		tw.Chain().TweenCallback(Callable.From(l.QueueFree));
	}
}
