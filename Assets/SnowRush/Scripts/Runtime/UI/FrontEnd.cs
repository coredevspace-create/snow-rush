using System;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    public enum MenuPage
    {
        Main,
        Modes,
        Maps,
        /// <summary>Personnalisation : équiper ce que l'on possède.</summary>
        Customize,
        /// <summary>Boutique : acheter avec la monnaie gagnée en jeu.</summary>
        Shop,
        Records,
        Achievements,
        Settings,
        Credits,
        /// <summary>Cadeaux : calendrier de 7 jours et coffres gratuits.</summary>
        Gifts,
        /// <summary>Missions du jour et de la semaine, multiplicateur de score permanent.</summary>
        Missions,
        /// <summary>Route des sommets : paliers de récompenses débloqués avec les flocons gagnés en jouant.</summary>
        Road,
        /// <summary>Collection : compteurs par rayon et sets assortis avec leur bonus (ouverte depuis la personnalisation).</summary>
        Collection,
    }

    /// <summary>
    /// Navigation de toute l'interface : menus, HUD de course, pause, écran de fin, fenêtres d'information et
    /// messages courts. Code sans dépendance au moteur (hors types de base), dessiné sur un <see cref="UiCanvas"/>.
    /// </summary>
    public sealed class FrontEnd
    {
        public MenuPage Page { get; private set; } = MenuPage.Main;
        /// <summary>Temps passé sur la page (animations d'entrée).</summary>
        public float PageTime { get; private set; }

        private MenuPage _returnPage = MenuPage.Main;
        private SessionPhase _lastPhase = (SessionPhase)(-1);

        // Fenêtre ouverte (titre non nul) : information (COMPRIS) ou confirmation (ANNULER / action).
        private string _modalTitle;
        private string _modalText;
        private string _modalIcon;
        private string _modalImage;
        private UiFit _modalImageFit;
        private Color _modalAccent;
        private Action<IGameSession> _modalConfirm;
        private string _modalConfirmLabel;
        private string _modalConfirmIcon;
        private UiButtonStyle _modalConfirmStyle;
        private int _modalPrice;
        private int _modalOldPrice;
        private bool _modalPriceGems;
        private float _modalTime;

        private string _toast;
        private float _toastTime = -100f;

        private readonly HudScreen _hud = new HudScreen();
        private readonly ResultsScreen _results = new ResultsScreen();
        private readonly MenuScreens _menus = new MenuScreens();
        private readonly CustomizeScreen _customize = new CustomizeScreen();
        private readonly ShopScreen _shop = new ShopScreen();
        private readonly RewardsScreen _gifts = new RewardsScreen();
        private readonly MissionsScreen _missions = new MissionsScreen();
        private readonly RoadScreen _road = new RoadScreen();
        private readonly CollectionScreen _collection = new CollectionScreen();
        private readonly PisteMapScreen _pistes = new PisteMapScreen();

        /// <summary>Plein écran des récompenses (coffre à ouvrir, cadeau reçu), par-dessus les menus.</summary>
        public RewardOverlay Rewards { get; } = new RewardOverlay();
        private ShopTab _shopTab = ShopTab.Offers;
        private string _shopFocus;

        /// <summary>Rideau de passage entre deux écrans ; la page demandée s'affiche quand il couvre l'écran.</summary>
        private readonly ScreenWipe _wipe = new ScreenWipe();
        private bool _pendingNav;
        private MenuPage _pendingPage;
        private ShopTab _pendingShopTab;
        private string _pendingShopFocus;

        /// <summary>Aperçu 3D du rider qu'on fait tourner au doigt (boutique et personnalisation).</summary>
        public ShowcaseTurntable Turntable { get; } = new ShowcaseTurntable();

        private bool ShowcasePage => Page == MenuPage.Customize || Page == MenuPage.Shop;

        /// <summary>Pages où l'on fait tourner le rider au doigt : l'accueil, la boutique et la personnalisation.</summary>
        private bool TurnablePage => ShowcasePage || Page == MenuPage.Main;

        /// <summary>
        /// Fond illustré derrière le rider : la boutique et la personnalisation ont leur pièce du chalet ; l'accueil et
        /// les autres pages du menu, la montagne de jour ou de nuit (comme l'éclairage du rider).
        /// </summary>
        public static string BackdropOf(MenuPage page, IGameSession s)
        {
            switch (page)
            {
                case MenuPage.Shop: return "bg_shop";
                case MenuPage.Customize:
                case MenuPage.Collection: return "bg_customize";
                case MenuPage.Gifts:
                case MenuPage.Missions:
                case MenuPage.Road: return "bg_rewards";
                default: return s.IsNight ? "bg_menu_night" : "bg_menu_day";
            }
        }

        public void Draw(UiCanvas ui, IGameSession s)
        {
            if (s.Phase != _lastPhase) OnPhaseChanged(ui, s);
            if (_wipe.Update(ui.DeltaTime) && _pendingNav)
            {
                // Le rideau couvre l'écran : la page change derrière lui.
                _pendingNav = false;
                Switch(_pendingPage, s, _pendingShopTab, _pendingShopFocus);
            }
            PageTime += ui.DeltaTime;

            bool modal = _modalTitle != null;
            bool passing = _wipe.Active;
            ui.InputEnabled = !modal && !Rewards.Active && !passing;
            switch (s.Phase)
            {
                case SessionPhase.Menu:
                    // Missions du jour (et de la semaine) tirées dès qu'on arrive au menu, un nouveau jour.
                    if (Missions.Refresh(s.Profile, s.Today)) s.SaveProfile();
                    s.Showcase = ShowcasePage ? ShowcaseView.Customize : ShowcaseView.Menu;
                    s.Backdrop = BackdropOf(Page, s);
                    DrawMenuPage(ui, s);
                    s.PreviewYaw = TurnablePage ? Turntable.Yaw : 0f;
                    s.PreviewOrbit = TurnablePage ? new Vector2(Turntable.Pitch, Turntable.Zoom) : new Vector2(0f, 1f);
                    break;
                case SessionPhase.Countdown:
                case SessionPhase.Running:
                    s.Showcase = ShowcaseView.None;
                    s.Backdrop = null;
                    _hud.Draw(ui, s, this);
                    break;
                case SessionPhase.Finished:
                    s.Showcase = ShowcaseView.None;
                    s.Backdrop = null;
                    _results.Draw(ui, s, this);
                    break;
            }
            ui.InputEnabled = !modal && !passing;
            if (s.Phase == SessionPhase.Menu) Rewards.Draw(ui, s);
            ui.InputEnabled = true;

            if (modal) DrawModal(ui, s);
            _wipe.Draw(ui);
            DrawToast(ui);
            if (s.Profile.ShowFps)
                ui.Text(new Rect(ui.Safe.center.x - 100f, ui.Safe.yMax - 44f, 200f, 40f), UiFormat.Join(null, Mathf.RoundToInt(s.Fps), " FPS"), 28f,
                        UiTheme.Green, UiFont.Bold, UiAlign.Center, UiTextFx.Outline);
        }

        private void OnPhaseChanged(UiCanvas ui, IGameSession s)
        {
            var previous = _lastPhase;
            _lastPhase = s.Phase;
            _pendingNav = false;
            // Départ d'une course (JOUER, REJOUER) et retour au menu : la bande part de l'écran couvert et cache la coupe
            // de caméra. Pas à l'arrivée : l'écran de fin a sa propre entrée (« ARRIVÉE ! »).
            if (s.Phase == SessionPhase.Countdown && (int)previous >= 0) _wipe.Start(true, true);
            else if (s.Phase == SessionPhase.Menu && (int)previous >= 0) _wipe.Start(false, true);
            else _wipe.Stop();
            if (s.Phase == SessionPhase.Countdown) _hud.Reset(s);
            if (s.Phase == SessionPhase.Finished) _results.Reset();
            if (s.Phase != SessionPhase.Menu) Rewards.Hide();
            if (s.Phase == SessionPhase.Menu)
            {
                Page = MenuPage.Main;
                PageTime = 0f;
                Turntable.Reset(); // retour au menu : le rider de l'accueil se présente de face
                if (previous == SessionPhase.Running || previous == SessionPhase.Countdown)
                {
                    if (s.AbandonedCoins > 0) Toast($"Partie abandonnée : {s.AbandonedCoins} pièces gardées");
                }
                s.AbandonedCoins = 0;
            }
        }

        private void DrawMenuPage(UiCanvas ui, IGameSession s)
        {
            switch (Page)
            {
                case MenuPage.Main: _menus.DrawMain(ui, s, this); break;
                case MenuPage.Modes: _menus.DrawModes(ui, s, this); break;
                case MenuPage.Maps: _pistes.Draw(ui, s, this); break;
                case MenuPage.Customize: _customize.Draw(ui, s, this); break;
                case MenuPage.Shop: _shop.Draw(ui, s, this); break;
                case MenuPage.Records: _menus.DrawRecords(ui, s, this); break;
                case MenuPage.Achievements: _menus.DrawAchievements(ui, s, this); break;
                case MenuPage.Settings: _menus.DrawSettings(ui, s, this); break;
                case MenuPage.Credits: _menus.DrawCredits(ui, s, this); break;
                case MenuPage.Gifts: _gifts.Draw(ui, s, this); break;
                case MenuPage.Missions: _missions.Draw(ui, s, this); break;
                case MenuPage.Road: _road.Draw(ui, s, this); break;
                case MenuPage.Collection: _collection.Draw(ui, s, this); break;
            }
        }

        // ------------------------------------------------------------------ Navigation

        /// <summary>
        /// Va sur une page du menu. Au menu, le rideau passe d'abord : la page change quand il couvre l'écran (sortie de
        /// l'ancienne page sous la bande, entrée de la nouvelle derrière elle).
        /// </summary>
        public void Navigate(MenuPage page, IGameSession s)
        {
            if (page == (_pendingNav ? _pendingPage : Page)) return;
            if (_lastPhase != SessionPhase.Menu)
            {
                Switch(page, s, _shopTab, _shopFocus);
                return;
            }
            // Le rideau arrive déjà : il suffit de changer de destination ; sinon, un nouveau passage.
            if (!_wipe.Covering) _wipe.Start(Depth(page) >= Depth(Page), false);
            _pendingNav = true;
            _pendingPage = page;
            _pendingShopTab = _shopTab;
            _pendingShopFocus = _shopFocus;
        }

        /// <summary>Profondeur d'une page (accueil 0, pages 1, sous-pages 2) : le rideau avance ou revient.</summary>
        private static int Depth(MenuPage page)
            => page == MenuPage.Main ? 0 : page == MenuPage.Credits || page == MenuPage.Collection ? 2 : 1;

        private void Switch(MenuPage page, IGameSession s, ShopTab shopTab, string shopFocus)
        {
            if (page == Page) return;
            if (page == MenuPage.Settings) _returnPage = Page == MenuPage.Credits ? _returnPage : Page;
            if (ShowcasePage)
            {
                // Fin de l'essayage : le rider reprend son équipement.
                s.PreviewBoard(null);
                s.PreviewLook(s.Profile.Look);
            }
            // En changeant de page, le rider se remet de face, à la distance normale.
            if (TurnablePage) Turntable.Reset();
            if (page == MenuPage.Customize) _customize.Open(s);
            if (page == MenuPage.Shop) _shop.Open(s, shopTab, shopFocus);
            if (page == MenuPage.Road) _road.Open();
            if (page == MenuPage.Maps) _pistes.Open(s);
            Page = page;
            PageTime = 0f;
        }

        /// <summary>
        /// Ouvre la boutique sur un rayon (depuis la personnalisation : « à débloquer en boutique » ; depuis la collection,
        /// sur l'objet qui manque à un set : <paramref name="focusKey"/>).
        /// </summary>
        public void OpenShop(ShopTab tab, IGameSession s, string focusKey = null)
        {
            _shopTab = tab;
            _shopFocus = focusKey;
            if (Page == MenuPage.Shop) _shop.Open(s, tab, focusKey);
            else Navigate(MenuPage.Shop, s);
            _shopTab = ShopTab.Offers; // depuis l'accueil, la boutique s'ouvre sur les offres du jour
            _shopFocus = null;
        }

        /// <summary>Retour depuis une page secondaire.</summary>
        public void Back(IGameSession s)
        {
            switch (Page)
            {
                case MenuPage.Credits: Navigate(MenuPage.Settings, s); break;
                case MenuPage.Collection: Navigate(MenuPage.Customize, s); break;
                case MenuPage.Settings: Navigate(_returnPage == MenuPage.Settings ? MenuPage.Main : _returnPage, s); break;
                default: Navigate(MenuPage.Main, s); break;
            }
        }

        public void HandleTopBar(UiKit.TopBarAction action, IGameSession s)
        {
            switch (action)
            {
                case UiKit.TopBarAction.BuyCoins:
                    // Pas de paquets de monnaie : tout s'achète avec ce que l'on gagne en jeu.
                    Info("PIÈCES", "Les pièces se ramassent sur la piste, en Descente comme en Sans fin. Elles achètent riders, " +
                                   "planches et accessoires en boutique. Aucun achat en argent réel.", "coin");
                    break;
                case UiKit.TopBarAction.BuyGems:
                    Info("GEMMES", "Les gemmes se gagnent en montant de niveau, en réussissant des succès et en décrochant les " +
                                   "étoiles des pistes. Elles achètent les objets épiques et légendaires de la boutique. Aucun achat " +
                                   "en argent réel.", "gem");
                    break;
                case UiKit.TopBarAction.Premium:
                    ComingSoon("PASSE PREMIUM", "Le Passe Premium arrivera avec les achats sécurisés (vérifiés sur serveur). " +
                                                "Il n'est pas encore en vente : aucun paiement n'est possible dans cette version.", "premium");
                    break;
                case UiKit.TopBarAction.Settings:
                    Navigate(MenuPage.Settings, s);
                    break;
            }
        }

        // ------------------------------------------------------------------ Fenêtres et messages

        /// <summary>Fenêtre d'information pour une fonction pas encore disponible (jamais de faux achat).</summary>
        public void ComingSoon(string title, string text, string icon = "info") => OpenModal(title, text, icon);

        /// <summary>Fenêtre d'information illustrée par une image de Resources/UI (« coin », « gem »).</summary>
        private void Info(string title, string text, string image)
        {
            OpenModal(title, text, null);
            _modalImage = image;
            _modalImageFit = UiFit.Contain;
            _modalAccent = image == "gem" ? UiTheme.Gem : UiTheme.Gold;
        }

        /// <summary>Demande une confirmation : ANNULER, ou <paramref name="label"/> qui lance <paramref name="onConfirm"/>.</summary>
        public void Confirm(string title, string text, string icon, string label, string labelIcon, UiButtonStyle style,
                            Action<IGameSession> onConfirm)
        {
            OpenModal(title, text, icon);
            _modalConfirm = onConfirm;
            _modalConfirmLabel = label;
            _modalConfirmIcon = labelIcon;
            _modalConfirmStyle = style;
        }

        /// <summary>
        /// Confirmation d'achat : image de l'objet, prix (l'ancien barré pour une offre du jour), ANNULER / ACHETER.
        /// Toujours avec la monnaie gagnée en jeu.
        /// </summary>
        public void ConfirmPurchase(ShopItem item, int priceCoins, int priceGems, Action<IGameSession> onBuy)
        {
            bool gems = item.PaidInGems;
            string kind = item.KindName.ToLowerInvariant();
            string rarity = BoardCatalog.RarityName(item.Rarity).ToLowerInvariant();
            Confirm("ACHETER ?",
                    $"« {item.Name} » ({kind}, {rarity}), payé avec tes {(gems ? "gemmes" : "pièces")} gagnées en jeu.",
                    "cart", "ACHETER", "cart", UiButtonStyle.Primary, onBuy);
            _modalImage = item.Image;
            _modalImageFit = item.Kind == ShopItemKind.Rider ? UiFit.Cover : UiFit.Contain;
            _modalAccent = UiTheme.RarityColor(item.Rarity);
            _modalPriceGems = gems;
            _modalPrice = gems ? priceGems : priceCoins;
            _modalOldPrice = gems ? item.PriceGems : item.PriceCoins;
        }

        public void ConfirmReset()
            => Confirm("RÉINITIALISER ?",
                       "Toute la progression de cet appareil sera effacée : pièces, gemmes, niveau, riders, planches, accessoires, " +
                       "records et succès.", "restart", "EFFACER", "restart", UiButtonStyle.Danger, s =>
                       {
                           s.ResetProgress();
                           Toast("Progression réinitialisée");
                       });

        private void OpenModal(string title, string text, string icon)
        {
            _modalTitle = title;
            _modalText = text;
            _modalIcon = icon ?? "info";
            _modalImage = null;
            _modalConfirm = null;
            _modalPrice = _modalOldPrice = 0;
            _modalTime = 0f;
        }

        private void CloseModal()
        {
            _modalTitle = null;
            _modalConfirm = null;
        }

        public void Toast(string text)
        {
            _toast = text;
            _toastTime = float.NaN; // l'heure est prise à l'affichage
        }

        private void DrawModal(UiCanvas ui, IGameSession s)
        {
            _modalTime += ui.DeltaTime;
            float appear = Mathf.Clamp01(_modalTime / 0.18f);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), UiCanvas.WithAlpha(UiTheme.Dim, appear * 1.2f));

            float w = 980f;
            float textSize = 34f, lineHeight = textSize * 1.22f;
            var lines = UiTextWrap.Lines(ui, _modalText, textSize, UiFont.SemiBold, w - 120f);
            bool image = _modalImage != null;
            bool price = _modalPrice > 0;
            float top = image ? 104f : 62f; // le titre passe sous l'icône ou sous l'image
            float h = 330f + (top - 62f) + lines.Length * lineHeight + (price ? 96f : 0f);
            var panel = UiCanvas.Scale(UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.5f), w, h), 0.92f + 0.08f * appear);
            UiKit.Panel(ui, panel, 36f, UiTheme.PanelSolid);

            if (image)
            {
                var box = new Rect(panel.center.x - 82f, panel.y - 82f, 164f, 164f);
                ui.Fill(new Rect(box.x, box.y + 8f, box.width, box.height), new Color(0f, 0.01f, 0.05f, 0.35f), 32f);
                ui.Fill(box, UiTheme.PanelLight, 32f);
                ui.Fill(box, UiCanvas.WithAlpha(_modalAccent, 0.2f), 32f);
                ui.Image(UiCanvas.Inset(box, _modalImageFit == UiFit.Cover ? 6f : 14f), _modalImage, Color.white, _modalImageFit, 26f);
                ui.Border(box, _modalAccent, 4f, 32f);
            }
            else
            {
                var iconRect = new Rect(panel.center.x - 50f, panel.y - 50f, 100f, 100f);
                ui.Fill(iconRect, UiTheme.Blue, 50f);
                ui.Border(iconRect, new Color(1f, 1f, 1f, 0.5f), 4f, 50f);
                UiKit.Icon(ui, UiCanvas.Inset(iconRect, 24f), _modalIcon, Color.white);
            }

            ui.Text(new Rect(panel.x, panel.y + top, panel.width, 80f), _modalTitle, 62f, Color.white, UiFont.Black, UiAlign.Center);
            float ty = panel.y + top + 88f;
            for (int i = 0; i < lines.Length; i++)
                ui.Text(new Rect(panel.x + 60f, ty + i * lineHeight, panel.width - 120f, lineHeight), lines[i], textSize, UiTheme.TextDim,
                        UiFont.SemiBold, UiAlign.Center);
            if (price)
            {
                const float size = 58f;
                float pw = UiKit.PriceWidth(ui, _modalPrice, size, _modalOldPrice);
                UiKit.Price(ui, new Vector2(panel.center.x - pw * 0.5f, ty + lines.Length * lineHeight + 50f), _modalPrice, _modalPriceGems,
                            size, _modalOldPrice);
            }

            float by = panel.yMax - 130f;
            if (_modalConfirm != null)
            {
                if (UiKit.Button(ui, "modal_cancel", new Rect(panel.center.x - 330f, by, 300f, 96f), "ANNULER", null, UiButtonStyle.Dark)
                    || ui.BackPressed)
                    CloseModal();
                else if (UiKit.Button(ui, "modal_confirm", new Rect(panel.center.x + 30f, by, 300f, 96f), _modalConfirmLabel,
                                      _modalConfirmIcon, _modalConfirmStyle))
                {
                    var action = _modalConfirm;
                    CloseModal(); // avant l'action : elle peut ouvrir une autre fenêtre
                    action(s);
                }
            }
            else if (UiKit.Button(ui, "modal_ok", new Rect(panel.center.x - 170f, by, 340f, 96f), "COMPRIS", null, UiButtonStyle.Primary)
                     || ui.BackPressed)
            {
                CloseModal();
            }
        }

        private void DrawToast(UiCanvas ui)
        {
            if (_toast == null) return;
            if (float.IsNaN(_toastTime)) _toastTime = ui.Time;
            float age = ui.Time - _toastTime;
            const float life = 2.6f;
            if (age > life)
            {
                _toast = null;
                return;
            }
            float a = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((life - age) / 0.35f);
            float size = 34f;
            float w = ui.TextWidth(_toast, size, UiFont.Bold) + 80f;
            var r = new Rect(ui.W * 0.5f - w * 0.5f, ui.Safe.y + 130f - 20f * (1f - a), w, 74f);
            ui.Fill(r, UiCanvas.WithAlpha(UiTheme.PanelSolid, a), 37f);
            ui.Border(r, UiCanvas.WithAlpha(UiTheme.Sky, 0.5f * a), 3f, 37f);
            ui.Text(r, _toast, size, UiCanvas.WithAlpha(Color.white, a), UiFont.Bold, UiAlign.Center);
        }
    }
}
