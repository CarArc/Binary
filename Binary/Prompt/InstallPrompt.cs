using System;
using System.Drawing;
using System.Windows.Forms;

namespace Binary.Prompt
{
	/// <summary>
	/// Final confirmation shown after a user endscript has been loaded: where it installs, plus Install / Cancel.
	/// </summary>
	public class InstallPrompt : Form
	{
		private readonly CheckBox _runGame;

		public bool RunGame => this._runGame.Checked;

		public InstallPrompt(string modName, string gameFolder, int errorCount)
		{
			this.Text = "Install Mod";
			this.FormBorderStyle = FormBorderStyle.FixedDialog;
			this.StartPosition = FormStartPosition.CenterScreen;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.ShowInTaskbar = true;
			this.AutoScaleMode = AutoScaleMode.Dpi;
			this.ClientSize = new Size(520, errorCount > 0 ? 230 : 200);
			this.BackColor = Theme.MainBackColor;
			this.ForeColor = Theme.MainForeColor;
			this.Font = new Font("Segoe UI", 9F);

			try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

			var title = new Label()
			{
				Text = $"{modName} is loaded.",
				Font = new Font("Segoe UI", 12F, FontStyle.Bold),
				AutoSize = false,
				AutoEllipsis = true,
				Location = new Point(20, 18),
				Size = new Size(480, 26),
			};

			var info = new Label()
			{
				Text = "It will be installed to your game folder in:",
				AutoSize = true,
				Location = new Point(20, 52),
			};

			var path = new TextBox()
			{
				Text = gameFolder,
				ReadOnly = true,
				BorderStyle = BorderStyle.FixedSingle,
				BackColor = Theme.TextBoxBackColor,
				ForeColor = Theme.TextBoxForeColor,
				Location = new Point(20, 74),
				Size = new Size(480, 23),
				TabStop = false,
			};

			int y = 108;

			if (errorCount > 0)
			{
				var warn = new Label()
				{
					Text = $"⚠  {errorCount} script error(s) found. Details are in EndError.log.",
					ForeColor = Color.DarkOrange,
					AutoSize = true,
					Location = new Point(20, y),
				};

				this.Controls.Add(warn);
				y += 30;
			}

			this._runGame = new CheckBox()
			{
				Text = "Run the game when done",
				Checked = false,
				AutoSize = true,
				Location = new Point(20, y + 2),
			};

			var install = new Button()
			{
				Text = "  Install",
				DialogResult = DialogResult.OK,
				Size = new Size(110, 32),
				Location = new Point(this.ClientSize.Width - 20 - 110 - 10 - 90, this.ClientSize.Height - 48),
				TextImageRelation = TextImageRelation.ImageBeforeText,
				ImageAlign = ContentAlignment.MiddleLeft,
				Image = MakeGlyph('', 16, Theme.ButtonForeColor),
			};

			var cancel = new Button()
			{
				Text = "Cancel",
				DialogResult = DialogResult.Cancel,
				Size = new Size(90, 32),
				Location = new Point(this.ClientSize.Width - 20 - 90, this.ClientSize.Height - 48),
			};

			foreach (var button in new[] { install, cancel })
			{
				button.FlatStyle = FlatStyle.Flat;
				button.BackColor = Theme.ButtonBackColor;
				button.ForeColor = Theme.ButtonForeColor;
				button.FlatAppearance.BorderColor = Theme.ButtonFlatColor;
			}

			this.AcceptButton = install;
			this.CancelButton = cancel;
			this.Controls.AddRange(new Control[] { title, info, path, this._runGame, install, cancel });
			this.Shown += (s, e) => install.Focus();
		}

		// Draws a Windows icon-font glyph (Download arrow) so the button gets a crisp install icon.
		private static Image MakeGlyph(char glyph, int size, Color color)
		{
			foreach (var family in new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
			{
				using var font = new Font(family, size * 0.75F, GraphicsUnit.Pixel);
				if (font.Name != family) continue;

				var bitmap = new Bitmap(size + 4, size + 4);
				using (var g = Graphics.FromImage(bitmap))
				{
					g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
					using var brush = new SolidBrush(color);
					using var format = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
					g.DrawString(glyph.ToString(), font, brush, new RectangleF(0, 0, bitmap.Width, bitmap.Height), format);
				}

				return bitmap;
			}

			return null;
		}
	}
}
