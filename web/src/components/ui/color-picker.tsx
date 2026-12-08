"use client";

import { debounce } from "lodash";
import { Pipette, Plus } from "lucide-react";
import { type ChangeEvent, type ReactNode, useCallback, useMemo } from "react";
import { RgbaColorPicker } from "react-colorful";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";

const FALLBACK_RGBA = { r: 63, g: 93, b: 74, a: 1 };

const DEFAULT_CHILDREN = (
  <div className="flex aspect-square h-fit w-fit items-center justify-center rounded-full bg-gradient-to-br from-pink-300/20 via-violet-300/20 to-indigo-300/20 p-0.5">
    <div className="flex aspect-square size-8 items-center justify-center rounded-full bg-gradient-to-br from-pink-300 via-violet-300 to-indigo-300">
      <Pipette className="size-4 text-white" />
    </div>
  </div>
);

type TColorPicker = {
  value: string;
  onChange: (value: string) => void;
  handleAdd?: (value: string) => void;
  children?: ReactNode;
  disabled?: boolean;
};

function rgbaToHex(r: number, g: number, b: number, a = 1) {
  const toHex = (n: number) => n.toString(16).padStart(2, "0");
  const alpha = Number.isNaN(a) ? 255 : Math.round(a * 255);

  return `#${toHex(r)}${toHex(g)}${toHex(b)}${alpha === 255 ? "" : toHex(alpha)}`;
}

function hexToRgba(hex: string) {
  if (!hex) return null;
  let normalized = hex.replace(/^#/, "");

  if (normalized.length === 3) {
    normalized = normalized
      .split("")
      .map((char) => char + char)
      .join("");
  }

  if (normalized.length !== 6 && normalized.length !== 8) return null;

  const r = Number.parseInt(normalized.slice(0, 2), 16);
  const g = Number.parseInt(normalized.slice(2, 4), 16);
  const b = Number.parseInt(normalized.slice(4, 6), 16);
  const a =
    normalized.length === 8
      ? Number.parseInt(normalized.slice(6, 8), 16) / 255
      : 1;

  return { r, g, b, a };
}

function ColorPicker({
  value,
  onChange,
  handleAdd,
  children = DEFAULT_CHILDREN,
  disabled = false,
}: TColorPicker) {
  const color = useMemo(() => {
    const rgba = hexToRgba(value);
    return { hex: value, alpha: rgba ? rgba.a : 1 };
  }, [value]);

  const pickerColor = useMemo(
    () => hexToRgba(color.hex) ?? FALLBACK_RGBA,
    [color.hex],
  );

  const debouncedOnChange = useMemo(
    () => debounce((newValue: string) => onChange(newValue), 50),
    [onChange],
  );

  const handleChangeAlpha = (e: ChangeEvent<HTMLInputElement>) => {
    const newAlpha = Number.parseFloat(e.target.value);
    const rgba = hexToRgba(color.hex) ?? FALLBACK_RGBA;
    onChange(rgbaToHex(rgba.r, rgba.g, rgba.b, newAlpha));
  };

  const handleChangeColor = (e: ChangeEvent<HTMLInputElement>) => {
    onChange(e.target.value);
  };

  const handleColorChange = useCallback(
    (newColor: { r: number; g: number; b: number; a: number }) => {
      const { r, g, b, a } = newColor;
      debouncedOnChange(rgbaToHex(r, g, b, a));
    },
    [debouncedOnChange],
  );

  return (
    <Popover>
      <PopoverTrigger
        type="button"
        disabled={disabled}
        className="shrink-0 disabled:pointer-events-none disabled:opacity-50"
      >
        {children}
      </PopoverTrigger>
      <PopoverContent align="center" side="top" className="h-auto w-72 p-3">
        <div className="flex w-full flex-col items-center gap-3">
          <p className="font-medium text-sm">Selector de color</p>
          <RgbaColorPicker
            color={pickerColor}
            onChange={handleColorChange}
            className="!w-full aspect-square"
          />
          <div className="flex w-full items-center gap-2">
            <label className="shrink-0 text-muted-foreground text-xs">
              HEX
            </label>
            <Input
              className="tracking-widest"
              value={color.hex}
              onChange={handleChangeColor}
              autoComplete="off"
              spellCheck={false}
            />
            <Input
              type="number"
              min={0}
              max={1}
              step={0.01}
              value={color.alpha.toFixed(2)}
              onChange={handleChangeAlpha}
              className="w-16 tracking-widest"
              aria-label="Opacidad"
            />
          </div>
          {handleAdd ? (
            <Button
              type="button"
              className="w-full"
              onClick={() => handleAdd(value)}
            >
              <Plus className="size-4" />
              Agregar color
            </Button>
          ) : null}
        </div>
      </PopoverContent>
    </Popover>
  );
}

export default ColorPicker;
