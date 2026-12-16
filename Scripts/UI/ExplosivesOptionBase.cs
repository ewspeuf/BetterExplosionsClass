using System;
using System.Collections.Generic;

namespace BetterExplosivesClass
{
    internal abstract class ExplosivesOptionBase : RadicalMenuOption
    {
        public abstract void RefreshValueText();

        public override void OnParentMenuActivation()
        {
            base.OnParentMenuActivation();
            RefreshValueText();
        }
    }

    internal sealed class ExplosivesToggleOption : ExplosivesOptionBase
    {
        private Func<bool> _getter;
        private Action<bool> _setter;
        private bool _hasLast;
        private bool _lastValue;

        internal void Configure(Func<bool> getter, Action<bool> setter)
        {
            _getter = getter;
            _setter = setter;
            RefreshValueText();
        }

        public override bool IsOn()
        {
            return _getter != null && _getter();
        }

        public override void OnActivated()
        {
            base.OnActivated();
            Toggle();
        }

        public override bool OnSkimRight()
        {
            Toggle();
            return true;
        }

        public override bool OnSkimLeft()
        {
            Toggle();
            return true;
        }

        public override void OnRightClicked(bool mod1, bool mod2)
        {
            Toggle();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (_getter == null)
            {
                return;
            }

            bool current = _getter();
            if (!_hasLast || _lastValue != current)
            {
                RefreshValueText();
            }
        }

        private void Toggle()
        {
            if (_getter == null || _setter == null)
            {
                return;
            }

            _setter(!_getter());
            RefreshValueText();
        }

        public override void RefreshValueText()
        {
            if (_getter == null || valueText == null)
            {
                return;
            }

            bool val = _getter();
            _lastValue = val;
            _hasLast = true;
            valueText.localize = true;
            valueText.Render(val ? "on" : "off", false, true, true);
        }
    }

    internal sealed class ExplosivesResetOption : ExplosivesOptionBase
    {
        public override void RefreshValueText()
        {
        }

        public override void OnActivated()
        {
            base.OnActivated();

            if (Manager.menu == null || Manager.menu.centerPopUpText == null)
            {
                BetterExplosivesOptions.ResetToDefaults();
                return;
            }

            Manager.menu.centerPopUpText.StartNewDisplaySequence(
                "Reset Explosives settings to defaults?",
                null,
                menuInputCooldown: true,
                fadeTime: 0f,
                staticTime: 1.5f,
                useUnscaledTime: true,
                yPosition: 0f,
                textBackgroundAlpha: 1f,
                localize: false,
                TextManager.FontFace.boldMedium,
                response =>
                {
                    if (response.IsCancel)
                    {
                        return;
                    }

                    BetterExplosivesOptions.ResetToDefaults();
                },
                options: new List<string> { "cancelDialogue", "yes" },
                minWidth: 10f,
                backgroundAlpha: 0.9f,
                pauseGame: false);
        }
    }
}
