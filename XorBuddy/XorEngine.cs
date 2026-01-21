//
// XorEngine.cs
//
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace XorBuddy {
	public class XorEngine : IEnumerable<string> {

		private const char UNPRINTABLE_CHAR = '.';
		private const string FREQ_STRING = " etaonrishdlfcmugpywbvkxjqz";
		private readonly int[] FREQUENCIES =
			new int[] {1350, 1300, 1050, 810, 790, 710, 680, 630, 610, 520, 380, 340, 290, 270,
			250, 240, 200, 190, 190, 150, 140, 90, 40, 15, 13, 11, 7};

		private List<byte[]> samples;
		private byte[] key;
		private int row, col;
		private bool insert;
		private int trim = 0;

		public XorEngine() {
			samples = new List<byte[]>();
			row = 0;
			col = 0;
			key = new byte[0];
			insert = false;
		}

		// Properties to expose state to UI
		public List<byte[]> Samples { get { return samples; } }
		public byte[] Key { get { return key; } }
		public int Row { get { return row; } }
		public int Col { get { return col; } }
		public bool InsertMode { get { return insert; } }
		public int Trim { get { return trim; } }

		public void AddSample(byte[] sample) {
			samples.Add(sample);
		}

		public void AddFoldedSample(byte[] sample, int blocklength) {
			if (sample.Length < 1)
				return;
			samples = new List<byte[]>();
			int blocks = ((sample.Length - 1) / blocklength);
			for (int i = 0; i <= blocks; i++)
				AddSample(Utility.SubBuffer(sample, i * blocklength, i == blocks ? -1 : blocklength));
		}

		public byte[] GetSample(int ind) {
			return samples[ind];
		}

		public string GetString(int ind) {
			byte[] buf = new byte[samples[ind].Length];
			Buffer.BlockCopy(key, 0, buf, 0, key.Length < buf.Length ? key.Length : buf.Length);
			return Encoding.ASCII.GetString(Utility.XorBytes(samples[ind], buf));
		}

		public char GetUChar(byte b) {
			if ((b > 31) && (b < 127))
				return ((char) b);
			else return UNPRINTABLE_CHAR;
		}

		public string GetKeyedString(int ind) {
			var sb = new StringBuilder();
			for (int i = 0; i < samples[ind].Length; i++) {
				if ((i >= col) && (i < (col + key.Length))) {
					sb.Append(GetUChar((byte) (samples[ind][i] ^ key[i - col])));
				} else sb.Append(GetUChar(samples[ind][i]));
			}
			return sb.ToString();
		}

		public string GetSelectedText() {
			return Encoding.ASCII.GetString(GetSelectedBytes());
		}

		public byte[] GetSelectedBytes() {
			byte[] block;
			if (col > samples[row].Length)
				return new byte[0];
			if ((col + key.Length) > samples[row].Length)
				block = Utility.SubBuffer(samples[row], col);
			else
				block = Utility.SubBuffer(samples[row], col, key.Length);
			return Utility.XorBytes(block, key);
		}

		public long CountKeyed() {
			long counter = 0;
			for (int i = 0; i < samples.Count; i++) {
				var sample = samples[i];
				for (int j = col; j < (col + key.Length); j++)
					if (j < sample.Length) {
						byte b = (byte) (sample[j] ^ key[j - col]);
						int ind = FREQ_STRING.IndexOf(Char.ToLower((char) b));
						if (ind >= 0)
							counter += FREQUENCIES[ind];
					}
			}
			return counter;
		}

		private long CountColumn(int column) {
			long counter = 0;
			for (int i = 0; i < samples.Count; i++) {
				var sample = samples[i];
				if (column < sample.Length) {
					byte b = (byte) (sample[column] ^ key[column - col]);
					int ind = FREQ_STRING.IndexOf(Char.ToLower((char) b));
					if (ind >= 0)
						counter += FREQUENCIES[ind];
				}
			}
			return counter;
		}

		public void FindFirstOccurance(Action onAttempt = null) {
			int longest = 0;
			foreach (var sample in samples)
				if (sample.Length > longest)
					longest = sample.Length;
			for (int i = 0; i < samples.Count; i++) {
				MoveSelectionToRow(i);
				for (int j = 0; j < Math.Min(samples[i].Length - key.Length + 1, longest - key.Length - trim); j++) {
					MoveSelectionToColumn(j);
					if (onAttempt != null)
						onAttempt();
					if (Detect())
						return;
				}
			}
		}

		public byte[] AutoDetect(bool forceDetect = false, Action onAttempt = null, Action onLetter = null) {
			key = new byte[0];
			col = 0;
			int length = 0;
			foreach (byte[] sample in samples)
				if (sample.Length > length)
					length = sample.Length;

			for (int i = 0; i < length; i++) {
				long bestCount = 0;
				byte bestByte = 0;
				key = Utility.ConcatBuffer(key, new byte[1]);
				for (int j = 0; j < 256; j++) {
					key[i] = (byte) j;
					long c = CountColumn(key.Length - 1);
					if (forceDetect)
					if (!Detect())
						c = -1;
					if (c > bestCount) {
						bestCount = c;
						bestByte = (byte) j;
					}
					if (onAttempt != null)
						onAttempt();
				}
				key[i] = bestByte;
				if (onLetter != null)
					onLetter();
			}
			return key;
		}

		public bool Detect() {
			if (key.Length == 0)
				return false;
			for (int i = 0; i < samples.Count; i++) {
				var sample = samples[i];
				for (int j = col; j < (col + key.Length); j++)
					if (j < sample.Length) {
						byte b = (byte) (sample[j] ^ key[j - col]);
						if (!Char.IsLetterOrDigit((char) b) &&
							!Char.IsPunctuation((char) b) &&
							!((char) b).Equals(' ')	&& !(b == 0x0A) && !(b == 0x0D))
							return false;
					}
			}
			return true;
		}

		// State Modification Methods

		public void ToggleInsert() {
			insert = !insert;
		}

		public void AdjustTrim(int delta) {
			trim = Math.Max(0, trim + delta);
		}

		public void ModifyKey(char keyChar) {
			if (insert) {
				if (((int) keyChar != 0) && (col > 0)) {
					col--;
					var b = new byte[] {(byte) (samples[row][col] ^ keyChar)};
					key = Utility.ConcatBuffer(b, key);
				}
			} else if (((int) keyChar != 0) && ((col + key.Length) < samples[row].Length)) {
				var b = new byte[] {(byte) (samples[row][col + key.Length] ^ keyChar)};
				key = Utility.ConcatBuffer(key, b);
			}
		}

		public void DeleteKey() {
			if (key.Length > 0) {
				if (insert) {
					col++;
					key = Utility.SubBuffer(key, 1, key.Length-1);
				} else key = Utility.SubBuffer(key, 0, key.Length-1);
			}
		}

		public bool MoveToNextRow() {
			if (!(row < (samples.Count - 1)))
				return false;
			row++;
			return true;
		}

		public bool MoveToPrevRow() {
			if (row <= 0)
				return false;
			row--;
			return true;
		}

		public bool MoveSelectionUp() {
			if (row > 0) {
				byte[] b = GetSelectedBytes();
				row--;
				if (col >= (samples[row].Length - key.Length))
					col = Math.Max(0, samples[row].Length - key.Length);
				byte[] p;
				if ((col + key.Length) > samples[row].Length)
					p = Utility.SubBuffer(samples[row], col);
				else
					p = Utility.SubBuffer(samples[row], col, key.Length);
				key = Utility.XorBytes(b, p);
				return true;
			}
			return false;
		}

		public bool MoveSelectionDown() {
			if (row < (samples.Count - 1)) {
				byte[] b = GetSelectedBytes();
				row++;
				if (col >= (samples[row].Length - key.Length))
					col = Math.Max(0, samples[row].Length - key.Length);
				byte[] p;
				if ((col + key.Length) > samples[row].Length)
					p = Utility.SubBuffer(samples[row], col);
				else
					p = Utility.SubBuffer(samples[row], col, key.Length);
				key = Utility.XorBytes(b, p);
				return true;
			}
			return false;
		}

		public bool MoveSelectionLeft() {
			if (col > 0) {
				byte[] b = GetSelectedBytes();
				col--;
				byte[] p = Utility.SubBuffer(samples[row], col, key.Length);
				key = Utility.XorBytes(b, p);
				return true;
			}
			return false;
		}

		public bool MoveSelectionRight() {
			if (col < (samples[row].Length - key.Length)) {
				byte[] b = GetSelectedBytes();
				col++;
				byte[] p = Utility.SubBuffer(samples[row], col, key.Length);
				key = Utility.XorBytes(b, p);
				return true;
			}
			return false;
		}

		public bool MoveSelectionToColumn(int toColumn) {
			if ((toColumn <= (samples[row].Length - key.Length)) && (toColumn >= 0)){
				byte[] b = GetSelectedBytes();
				col = toColumn;
				byte[] p = Utility.SubBuffer(samples[row], col, key.Length);
				key = Utility.XorBytes(b, p);
				return true;
			}
			return false;
		}

		public bool MoveSelectionToRow(int toRow) {
			if ((toRow <= (samples.Count - 1)) && (toRow >= 0)){
				byte[] b = GetSelectedBytes();
				row = toRow;
				if (col >= (samples[row].Length - key.Length))
					col = Math.Max(0, samples[row].Length - key.Length);
				byte[] p;
				if ((col + key.Length) > samples[row].Length)
					p = Utility.SubBuffer(samples[row], col);
				else
					p = Utility.SubBuffer(samples[row], col, key.Length);
				key = Utility.XorBytes(b, p);
				return true;
			}
			return false;
		}

		// IEnumerable implementation
		public IEnumerator<string> GetEnumerator() {
			for (int i = 0; i < samples.Count; i++) {
				yield return GetString(i);
			}
		}

		IEnumerator IEnumerable.GetEnumerator() {
			return GetEnumerator();
		}
	}
}
