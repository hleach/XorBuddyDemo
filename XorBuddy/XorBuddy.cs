//
// XorBuddy.cs
//
// Copyright (c) 2014 Heath Leach
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace XorBuddy {
	public class XorBuddy {

		private const ConsoleColor HIGHLIGHT_COLD = ConsoleColor.DarkBlue;
		private const ConsoleColor HIGHLIGHT_HOT = ConsoleColor.DarkRed;

		private XorEngine engine;
		private int wd, ht;
		private bool running;

		public XorBuddy(XorEngine engine) {
			this.engine = engine;
		}

		public void AddSample(byte[] sample) {
			engine.AddSample(sample);
		}

		public void AddFoldedSample(byte[] sample, int blocklength) {
			engine.AddFoldedSample(sample, blocklength);
		}

		private void WriteLineColorString(string s, ConsoleColor color, int ind, int count) {
			if (ind >= s.Length) {
				Console.WriteLine(s);
				return;
			}
			Console.Write(s.Substring(0, ind));
			Console.BackgroundColor = color;

			if ((ind + count) >= s.Length) {
				Console.WriteLine(s.Substring(ind));
				Console.ResetColor();
				return;
			}
			Console.Write(s.Substring(ind, count));
			Console.ResetColor();
			Console.WriteLine(s.Substring(ind+count));
		}

		private void ClearToEOL() {
			int line = Console.CursorTop;
			if ((line < 0) || (line > Console.WindowHeight))
				return;
			Console.SetCursorPosition(0, line);
			Console.Write(new string(' ', Console.WindowWidth)); 
			Console.SetCursorPosition(0, line);
		}

		private void Display() {
			ConsoleColor color = HIGHLIGHT_COLD;
			if (engine.Detect())
				color = HIGHLIGHT_HOT;
			if ((wd != Console.WindowWidth) || (ht != Console.WindowHeight)) {
				wd = Console.WindowWidth;
				ht = Console.WindowHeight;
				Console.Clear();				
			} else 
				Console.SetCursorPosition(0, 0);
			if (Console.WindowHeight < (engine.Samples.Count + 3))
				Console.Clear();
			for (int i = 0; i < engine.Samples.Count; i++) {
				var sample = engine.Samples[i];
				if (engine.Row == i) {
					Console.BackgroundColor = color;
					Console.Write("{0:d2}: ", i);
					Console.WriteLine(engine.GetKeyedString(i));
					Console.ResetColor();			
				}
				else {
					Console.Write("{0:d2}: ", i);
					WriteLineColorString(engine.GetKeyedString(i), color, engine.Col, engine.Key.Length);
				}
			}
			Console.WriteLine();
			Console.WriteLine("Type to enter test plain text. Use Page and Arrow Keys to move.");
			ClearToEOL();
			Console.WriteLine("Press F9 to search current selection. F2/F3 to adjust trim ({0}).", engine.Trim);
			ClearToEOL();
			Console.WriteLine("Press Insert to toggle insertion ({0}), End to Stop and F10 to guess.", engine.InsertMode ? "on" : "off");
			ClearToEOL();
			Console.Write("({0}): ", Utility.BytesToEscapedStr(engine.GetSelectedBytes(), true));
		}

		private void Command() {
			var ki = Console.ReadKey(true);
			switch (ki.Key) {
				case ConsoleKey.PageUp:
					engine.MoveToPrevRow();
					break;	
				case ConsoleKey.PageDown:
					engine.MoveToNextRow();
					break;	
				case ConsoleKey.UpArrow:
					engine.MoveSelectionUp();
					break;	
				case ConsoleKey.DownArrow:
					engine.MoveSelectionDown();
					break;	
				case ConsoleKey.LeftArrow:
					engine.MoveSelectionLeft();
					break;	
				case ConsoleKey.RightArrow:
					engine.MoveSelectionRight();
					break;	
				case ConsoleKey.Backspace:
				case ConsoleKey.Delete:
					engine.DeleteKey();
					break;
				case ConsoleKey.F2:
					engine.AdjustTrim(1);
					break;
				case ConsoleKey.F3:
					engine.AdjustTrim(-1);
					break;
				case ConsoleKey.Insert:
					engine.ToggleInsert();
					break;
				case ConsoleKey.F9:
					engine.FindFirstOccurance(() => Display());
					break;
				case ConsoleKey.F10:
					engine.AutoDetect(true, () => Display(), () => Display());
					break;
				case ConsoleKey.End:
					running = false;
					break;
			}
			engine.ModifyKey(ki.KeyChar);
		}

		public void RunUI() {
			Console.CursorVisible = false;
			running = true;
			while(running) {
				Display();
				Command();
			}
			Console.WriteLine();
			Console.WriteLine();
			Console.WriteLine("Your key is:");
			Console.WriteLine(Utility.BytesToHexStrF(engine.Key, 8, 4));
			Console.CursorVisible = true;
		}
	}
}
