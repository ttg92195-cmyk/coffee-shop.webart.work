using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The size and place of one letter the shaper wants drawn. All numbers are fractions of the font
	/// size (em), so the same layout works at every size. <see cref="InkLeft"/> is where the left edge of
	/// the letter's ink lands from the line start; <see cref="BaselineDy"/> moves the letter's own baseline
	/// (kinzi hangs above, subjoined letters below); <see cref="Advance"/> is how far the pen moves on.
	/// </summary>
	public struct MyanmarGlyph
	{
		public char Letter;
		public float InkLeft;
		public float BaselineDy;
		public float Scale;
		public float Advance;

		public MyanmarGlyph(char letter, float inkLeft, float baselineDy, float scale, float advance)
		{
			Letter = letter;
			InkLeft = inkLeft;
			BaselineDy = baselineDy;
			Scale = scale;
			Advance = advance;
		}
	}

	/// <summary>One shaped line: its letters in draw order and the pen width it fills.</summary>
	public sealed class MyanmarLine
	{
		public readonly List<MyanmarGlyph> Glyphs = new List<MyanmarGlyph>();
		public float Width;
	}

	/// <summary>
	/// Myanmar layout for renderers that have no shaping engine. The stored Unicode order already equals
	/// the draw order for the marks ိ ီ ု ် ့ ွ ှ and the vowel signs ာ ါ း ံ, because their ink hangs
	/// back over the letter before them. Three things a plain renderer cannot do are rebuilt here:
	/// - ေ (U+1031) is stored after its letter but drawn before it, ahead of ြ (the HarfBuzz order,
	///   e.g. နေ့ draws as ေ န ့); Padauk's raw ေ glyph is a full-width letter, so it must be moved;
	/// - the kinzi (င ် ္): the three stored signs are dropped and a small င ် is drawn above the next letter;
	/// - the stacked letter (္ C): the virama is dropped and C is drawn again, smaller, below its letter.
	/// The constants were tuned against Padauk shaped with HarfBuzz (scripts/tune_constants.py).
	/// </summary>
	public static class MyanmarShape
	{
		/// <summary>
		/// Advances and ink offsets of the letters, in em. Given by the font at run time
		/// (<see cref="MyanmarText"/>) and by a table in the tests, so the shaper itself needs no Unity.
		/// </summary>
		public interface IMetrics
		{
			/// <summary>Pen advance in em, or a negative number when the font does not have the letter.</summary>
			float Advance(char letter);

			/// <summary>The left edge of the ink in em from the pen (marks hang back over their letter).</summary>
			float InkLeft(char letter);

			/// <summary>The top of the ink in em above the baseline.</summary>
			float InkTop(char letter);
		}

		// kinzi: a small င ် above the letter that follows the င ် ္ sequence.
		internal const float KinziScale = 0.50f;
		internal const float KinziDx = -0.15f;
		internal const float KinziDy = 0.42f;

		// stacked letter: a smaller copy below the letter before the ္.
		internal const float SubjoinedScale = 0.82f;
		internal const float SubjoinedDx = -0.43f;
		internal const float SubjoinedDy = -0.45f;

		// ှ after ွ (one syllable): ှ is drawn under and a little right, so the two do not cover each other.
		internal const float HaBelowWaDx = 0.15f;
		internal const float HaBelowWaDy = -0.25f;

		/// <summary>The vertical metrics of Padauk (hhea), so a line is exactly as tall as the font wants.</summary>
		public const float Ascent = 0.986f;
		public const float Descent = 0.488f;
		public const float LineHeight = Ascent + Descent; // 1.474 em

		/// <summary>An upper bound for lines drawn without wrapping (world signs).</summary>
		public const float SignWidthEm = 40f;

		public static bool IsConsonant(char c) => c >= '\u1000' && c <= '\u1021';
		public static bool IsMedial(char c) => c >= '\u103B' && c <= '\u103E';

		/// <summary>Shapes a whole text (with \n line breaks and wrapping) into lines of placed letters.</summary>
		public static void Layout(string text, IMetrics metrics, bool wrap, float maxWidthEm, List<MyanmarLine> lines)
		{
			lines.Clear();
			if (string.IsNullOrEmpty(text)) return;
			var space = metrics.Advance(' ');
			var spaceAdvance = space > 0f ? space : 0.30f;
			var word = new List<MyanmarGlyph>();
			var chunk = new List<MyanmarGlyph>();
			var line = new MyanmarLine();
			var start = 0;
			while (start <= text.Length)
			{
				var end = start;
				while (end < text.Length && text[end] != ' ' && text[end] != '\n') end++;
				if (end > start) ShapeWord(text, start, end, metrics, word);
				if (word.Count > 0)
				{
					var wordWidth = WidthOf(word);
					var gap = line.Glyphs.Count > 0 ? spaceAdvance : 0f;
					if (wrap && line.Width + gap + wordWidth > maxWidthEm && line.Glyphs.Count > 0)
					{
						lines.Add(line);
						line = new MyanmarLine();
						gap = 0f;
					}
					if (wrap && wordWidth > maxWidthEm)
					{
						// A single word wider than the box is cut at whole clusters.
						var at = 0;
						var first = true;
						while (at < word.Count)
						{
							chunk.Clear();
							var width = 0f;
							while (at < word.Count)
							{
								var next = width + word[at].Advance;
								if (chunk.Count > 0 && next > maxWidthEm && CanBreakWordAt(word, at)) break;
								chunk.Add(word[at]);
								width = next;
								at++;
							}
							if (!first && line.Glyphs.Count > 0)
							{
								lines.Add(line);
								line = new MyanmarLine();
							}
							AppendChunk(line, chunk, first ? gap : 0f);
							first = false;
						}
					}
					else
					{
						AppendChunk(line, word, gap);
					}
					word.Clear();
				}
				if (end >= text.Length) break;
				if (text[end] == '\n')
				{
					lines.Add(line);
					line = new MyanmarLine();
				}
				start = end + 1;
			}
			lines.Add(line);
		}

		/// <summary>The pen width of a shaped word.</summary>
		public static float WidthOf(List<MyanmarGlyph> glyphs)
		{
			var width = 0f;
			for (var i = 0; i < glyphs.Count; i++) width += glyphs[i].Advance;
			return width;
		}

		/// <summary>Appends already shaped letters to the line, moved into line space, with a space in front.</summary>
		static void AppendChunk(MyanmarLine line, List<MyanmarGlyph> glyphs, float gap)
		{
			var pen = line.Width;
			if (gap > 0f)
			{
				pen += gap;
			}
			for (var i = 0; i < glyphs.Count; i++)
			{
				var glyph = glyphs[i];
				line.Glyphs.Add(new MyanmarGlyph(glyph.Letter, pen + glyph.InkLeft, glyph.BaselineDy, glyph.Scale, glyph.Advance));
			}
			line.Width = pen + WidthOf(glyphs);
		}

		/// <summary>Letters that hang on the cluster before them: medials, vowels, asat, dot, visarga, anusvara.</summary>
		static bool IsMarkOfCluster(char c)
		{
			return IsMedial(c) || (c >= '\u102C' && c <= '\u1038') || c == '\u102B' || c == '\u103A' || c == '\u1039';
		}

		/// <summary>
		/// A cut may open a new piece only on a letter that carries its own width: never on a mark, a
		/// kinzi, a subjoined letter or the ွှ ှ (all of them hang on the cluster before them, so a split
		/// cluster must not leave them behind or pile them up), and never right after ြ or ေ — those two
		/// are drawn before their letter, so the cut would tear the cluster apart. A piece may start
		/// with ေ, because it leads its own cluster.
		/// </summary>
		static bool CanBreakWordAt(List<MyanmarGlyph> word, int index)
		{
			if (index <= 0) return false;
			if (word[index].Letter == '\u1031') return true;
			if (IsMarkOfCluster(word[index].Letter) || word[index].Advance <= 0f) return false;
			var previous = word[index - 1].Letter;
			return previous != '\u103C' && previous != '\u1031';
		}

		/// <summary>Shapes one word (no spaces inside): storage order is the draw order, except ေ and ြ
		/// which are drawn before their letter, and kinzi and stacks which are rebuilt.</summary>
		public static void ShapeWord(string text, int start, int end, IMetrics metrics, List<MyanmarGlyph> glyphs)
		{
			glyphs.Clear();
			var pen = 0f;
			var pendingKinzi = false;
			var raPlaced = false;
			var shwePlaced = false;
			var previous = '\0';
			for (var i = start; i < end;)
			{
				var letter = text[i];
				// ြ drawn before its letter by the branch below: skip it here, in storage order.
				if (letter == '\u103C' && raPlaced)
				{
					raPlaced = false;
					i += 1;
					continue;
				}
				// ေ drawn before its letter by the branch below: skip it here, in storage order.
				if (letter == '\u1031' && shwePlaced)
				{
					shwePlaced = false;
					i += 1;
					continue;
				}
				// kinzi: င ် ္ — drawn above the next letter instead of inline.
				if (letter == '\u1004' && i + 2 < end && text[i + 1] == '\u103A' && text[i + 2] == '\u1039')
				{
					pendingKinzi = true;
					i += 3;
					continue;
				}
				// stacked letter: ္ C — C drawn again below the letter before the ္.
				if (letter == '\u1039')
				{
					if (i + 1 < end && IsConsonant(text[i + 1]))
					{
						var below = text[i + 1];
						var belowAdvance = metrics.Advance(below);
						var belowLeft = belowAdvance >= 0f ? metrics.InkLeft(below) : 0f;
						glyphs.Add(new MyanmarGlyph(below, pen + SubjoinedDx + belowLeft * SubjoinedScale, SubjoinedDy, SubjoinedScale, 0f));
						i += 2;
						continue;
					}
					i += 1;
					continue;
				}
				// ွ ှ in one syllable: ှ is moved under the ွ so the two marks stay readable.
				if (letter == '\u103E' && previous == '\u103D')
				{
					glyphs.Add(new MyanmarGlyph(letter, pen + HaBelowWaDx + metrics.InkLeft(letter), HaBelowWaDy, 1f, 0f));
					previous = letter;
					i += 1;
					continue;
				}
				// ေ sits before its letter: HarfBuzz draws ေ first, then ြ, then the letter
				// (ကြောင်း draws as ေ ြ က ာ င ် း). Look ahead over the medials of this cluster;
				// the stored ေ is skipped at the top of the loop.
				if (IsConsonant(letter) && !shwePlaced)
				{
					for (var j = i + 1; j < end; j++)
					{
						var ahead = text[j];
						if (ahead == '\u1031')
						{
							var shweAdvance = metrics.Advance('\u1031');
							var shweLeft = shweAdvance >= 0f ? metrics.InkLeft('\u1031') : 0f;
							if (shweAdvance < 0f) shweAdvance = 0.562f; // the font misses it: a letter's width.
							glyphs.Add(new MyanmarGlyph('\u1031', pen + shweLeft, 0f, 1f, shweAdvance));
							pen += shweAdvance;
							shwePlaced = true;
							break;
						}
						if (!IsMedial(ahead)) break;
					}
				}
				// ြ wraps around its letter: HarfBuzz draws it before the letter, so the letter
				// paints over the bowl and the tail stays on the left. ျ ွ ှ keep their storage place.
				if (letter != '\u103C' && i + 1 < end && text[i + 1] == '\u103C')
				{
					var raAdvance = metrics.Advance('\u103C');
					if (raAdvance < 0f) raAdvance = 0.168f;
					var raLeft = metrics.InkLeft('\u103C');
					glyphs.Add(new MyanmarGlyph('\u103C', pen + raLeft, 0f, 1f, raAdvance));
					pen += raAdvance;
					raPlaced = true;
					// the letter itself is drawn by the normal path below; the stored ြ is skipped at the top.
				}
				var advance = metrics.Advance(letter);
				var inkLeft = advance >= 0f ? metrics.InkLeft(letter) : 0f;
				if (advance < 0f) advance = 0.55f; // the font misses it: give it a letter's width.
				glyphs.Add(new MyanmarGlyph(letter, pen + inkLeft, 0f, 1f, advance));
				if (pendingKinzi && IsConsonant(letter))
				{
					// the small င ် above this letter, from the င ် ္ seen before it.
					var kinziLeft = pen + KinziDx;
					var kinziAdvance = metrics.Advance('\u1004');
					var kinziInk = kinziAdvance >= 0f ? metrics.InkLeft('\u1004') : 0f;
					glyphs.Add(new MyanmarGlyph('\u1004', kinziLeft, KinziDy, KinziScale, 0f));
					var asatInk = metrics.InkLeft('\u103A');
					glyphs.Add(new MyanmarGlyph('\u103A', kinziLeft + (kinziInk + kinziAdvance * 0.6f) * KinziScale, KinziDy, KinziScale, 0f));
					pendingKinzi = false;
				}
				previous = letter;
				pen += advance;
				i += 1;
			}
		}
	}
}
