export type Point = readonly [number, number];
export type Transform = readonly [number, number, number];

/** "Giro" mark parameters, 256-unit grid. */
export interface SymbolGeometry {
  t: number;
  angle: number;
  apexY: number;
  endX: number;
  walls: readonly number[];
  wallW: number;
  bottom: number;
  gap: number;
  flatTop?: number;
}

export interface SymbolShape {
  roof: Point[];
  walls: Point[][];
}

export interface SymbolScheme {
  roof: string;
  walls: string;
  d?: number;
}

export declare const C: { ink: string; emerald: string; deep: string; mint: string; steel: string };
export declare const MAIN: SymbolGeometry;
export declare const SMALL: SymbolGeometry;

export declare function f(n: number): string;
export declare function geo(g: SymbolGeometry, d?: number): SymbolShape;
export declare function poly(pts: readonly Point[], T?: Transform): string;
export declare function symbolPaths(g: SymbolGeometry, s: SymbolScheme, T?: Transform, d?: number): string;
export interface WordmarkLetter {
  d: string;
  light: boolean;
  end: number;
}

export declare function wordmarkLetters(T?: Transform): WordmarkLetter[];
export declare function wordmark(T?: Transform): { bold: string; light: string; width: number };
