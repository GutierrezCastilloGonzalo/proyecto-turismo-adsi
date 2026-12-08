"use client";

import { format, isValid, parse } from "date-fns";
import { CalendarIcon, ClockIcon, XIcon } from "lucide-react";
import { useEffect, useId, useState } from "react";

import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Input } from "@/components/ui/input";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import {
  DATE_LOCALE,
  formatDateDisplay,
  formatDateISO,
  parseDate,
  parseDateTimeString,
} from "@/lib/date";

type DatePickerFieldProps = {
  /** ISO 8601 date (`yyyy-MM-dd` o `yyyy-MM-ddTHH:mm`) o vacío. */
  value: string;
  onChange: (value: string) => void;
  onBlur?: () => void;
  disabled?: boolean;
  placeholder?: string;
  id?: string;
  "aria-invalid"?: boolean;
  defaultMonth?: Date;
  startMonth?: Date;
  endMonth?: Date;
  /** Muestra botón para limpiar la fecha. Por defecto `true`. */
  clearable?: boolean;
  className?: string;
  /** Habilita selección de hora (`HH:mm`) además de la fecha. */
  showTime?: boolean;
};

/** Inserta `/` automáticamente mientras se escriben dígitos (`dd/MM/yyyy`). */
function maskDateDigits(raw: string): string {
  const digits = raw.replace(/\D/g, "").slice(0, 8);
  if (digits.length <= 2) return digits;
  if (digits.length <= 4) {
    return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  }
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
}

/** Inserta `/` y `:` automáticamente mientras se escriben dígitos (`dd/MM/yyyy HH:mm`). */
function maskDateTimeDigits(raw: string): string {
  const digits = raw.replace(/\D/g, "").slice(0, 12);
  if (digits.length <= 2) return digits;
  if (digits.length <= 4) {
    return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  }
  if (digits.length <= 8) {
    return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
  }
  if (digits.length <= 10) {
    return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4, 8)} ${digits.slice(8)}`;
  }
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4, 8)} ${digits.slice(8, 10)}:${digits.slice(10)}`;
}

function parseDisplayDate(text: string, showTime: boolean): Date | null {
  const normalized = text.trim();
  if (!normalized) return null;

  const fmt = showTime ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy";
  const parsed = parse(normalized, fmt, new Date());
  if (!isValid(parsed)) return null;
  if (format(parsed, fmt) !== normalized) return null;
  return parsed;
}

function formatDateValue(d: Date, showTime: boolean): string {
  if (showTime) {
    return format(d, "yyyy-MM-dd'T'HH:mm");
  }
  return formatDateISO(d);
}

function formatDisplayValue(d: Date, showTime: boolean): string {
  if (showTime) {
    return format(d, "dd/MM/yyyy HH:mm", { locale: DATE_LOCALE });
  }
  return formatDateDisplay(d);
}

function startOfCalendarDay(d: Date): Date {
  return new Date(d.getFullYear(), d.getMonth(), d.getDate());
}

function isOutOfRange(date: Date, startMonth?: Date, endMonth?: Date): boolean {
  const day = startOfCalendarDay(date);
  if (startMonth && day < startOfCalendarDay(startMonth)) return true;
  if (endMonth && day > startOfCalendarDay(endMonth)) return true;
  return false;
}

/**
 * Campo de fecha con input editable (`dd/MM/yyyy` o `dd/MM/yyyy HH:mm`) + calendario en popover.
 * Valor controlado como string ISO para react-hook-form.
 */
export function DatePickerField({
  value,
  onChange,
  onBlur,
  disabled,
  placeholder,
  id,
  "aria-invalid": ariaInvalid,
  defaultMonth,
  startMonth,
  endMonth,
  clearable = true,
  className,
  showTime = false,
}: DatePickerFieldProps) {
  const defaultPlaceholder = showTime ? "dd/mm/aaaa hh:mm" : "dd/mm/aaaa";
  const effectivePlaceholder = placeholder ?? defaultPlaceholder;

  const date = value
    ? showTime
      ? parseDateTimeString(value)
      : parseDate(value)
    : undefined;

  const errorId = useId();
  const safeDefault = defaultMonth
    ? new Date(defaultMonth.getFullYear(), defaultMonth.getMonth(), 1)
    : undefined;

  const [text, setText] = useState(() =>
    date ? formatDisplayValue(date, showTime) : "",
  );
  const [focused, setFocused] = useState(false);
  const [localError, setLocalError] = useState<string | null>(null);
  const [month, setMonth] = useState<Date | undefined>(date ?? safeDefault);
  const [open, setOpen] = useState(false);

  // Time string for HH:mm input (e.g. "14:30")
  const timeString = date && showTime ? format(date, "HH:mm") : "00:00";

  // Sincroniza el input cuando cambia el valor externo (p. ej. calendario).
  useEffect(() => {
    if (focused) return;
    setText(date ? formatDisplayValue(date, showTime) : "");
    setLocalError(null);
  }, [date, focused, showTime]);

  const commitText = (raw: string) => {
    const normalized = raw.trim();

    if (!normalized) {
      setLocalError(null);
      setText("");
      if (value) onChange("");
      return;
    }

    const parsed = parseDisplayDate(normalized, showTime);
    if (!parsed) {
      setLocalError(
        showTime
          ? "Fecha u hora inválida. Usa el formato dd/mm/aaaa hh:mm."
          : "Fecha inválida. Usa el formato dd/mm/aaaa.",
      );
      return;
    }

    if (isOutOfRange(parsed, startMonth, endMonth)) {
      setLocalError("La fecha ingresada no está permitida.");
      return;
    }

    setLocalError(null);
    setText(formatDisplayValue(parsed, showTime));
    setMonth(parsed);
    onChange(formatDateValue(parsed, showTime));
  };

  const handleCalendarSelect = (selected: Date | undefined) => {
    if (!selected) return;
    if (isOutOfRange(selected, startMonth, endMonth)) return;

    let finalDate = selected;
    if (showTime) {
      const [h, m] = timeString.split(":").map(Number);
      finalDate = new Date(
        selected.getFullYear(),
        selected.getMonth(),
        selected.getDate(),
        h || 0,
        m || 0,
      );
    }

    setLocalError(null);
    setText(formatDisplayValue(finalDate, showTime));
    setMonth(finalDate);
    onChange(formatDateValue(finalDate, showTime));
    if (!showTime) {
      setOpen(false);
    }
  };

  const handleTimeChange = (newTime: string) => {
    if (!newTime) return;
    const baseDate = date ?? new Date();
    const [h, m] = newTime.split(":").map(Number);
    const updated = new Date(
      baseDate.getFullYear(),
      baseDate.getMonth(),
      baseDate.getDate(),
      h || 0,
      m || 0,
    );

    setLocalError(null);
    setText(formatDisplayValue(updated, showTime));
    onChange(formatDateValue(updated, showTime));
  };

  const handleClear = () => {
    setLocalError(null);
    setText("");
    onChange("");
  };

  const showError = Boolean(localError);
  const invalid = Boolean(ariaInvalid) || showError;

  return (
    // Sin `space-y-*`: Base UI inserta focus guards como hijos del popover al
    // abrirse y el margen automático desplazaría los campos contiguos.
    <div className={className}>
      <Popover
        open={open}
        onOpenChange={(isOpen) => {
          setOpen(isOpen);
          if (isOpen) setMonth(date ?? safeDefault);
        }}
      >
        <div className="relative">
          <Input
            id={id}
            value={text}
            disabled={disabled}
            placeholder={effectivePlaceholder}
            inputMode="numeric"
            autoComplete="off"
            spellCheck={false}
            aria-invalid={invalid}
            aria-describedby={showError ? errorId : undefined}
            className={clearable && value ? "pr-16" : "pr-10"}
            onChange={(e) => {
              const masked = showTime
                ? maskDateTimeDigits(e.target.value)
                : maskDateDigits(e.target.value);
              setText(masked);
              if (localError) setLocalError(null);
            }}
            onFocus={() => setFocused(true)}
            onBlur={(e) => {
              setFocused(false);
              commitText(e.target.value);
              onBlur?.();
            }}
            onKeyDown={(e) => {
              if (e.key === "Enter") {
                e.preventDefault();
                commitText((e.target as HTMLInputElement).value);
              }
              if (e.key === "ArrowDown" && !open) {
                e.preventDefault();
                setOpen(true);
              }
            }}
          />
          <div className="absolute top-1/2 right-1 flex -translate-y-1/2 items-center">
            {clearable && value && !disabled ? (
              <Button
                type="button"
                variant="ghost"
                size="icon-sm"
                className="size-7 text-muted-foreground"
                tabIndex={-1}
                aria-label="Limpiar fecha"
                onClick={handleClear}
              >
                <XIcon className="size-3.5" />
              </Button>
            ) : null}
            <PopoverTrigger
              disabled={disabled}
              render={
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  disabled={disabled}
                  tabIndex={-1}
                  aria-label="Abrir calendario"
                  className="size-7 text-muted-foreground"
                />
              }
            >
              <CalendarIcon className="size-3.5" />
            </PopoverTrigger>
          </div>
        </div>
        <PopoverContent className="w-auto p-0" align="start">
          <Calendar
            mode="single"
            locale={DATE_LOCALE}
            selected={date}
            onSelect={handleCalendarSelect}
            captionLayout="dropdown"
            month={month}
            onMonthChange={setMonth}
            startMonth={startMonth}
            endMonth={endMonth}
            disabled={(day) => isOutOfRange(day, startMonth, endMonth)}
          />
          {showTime && (
            <div className="flex items-center justify-between border-t p-3 bg-muted/20 gap-2">
              <div className="flex items-center gap-1.5 text-xs text-muted-foreground font-medium">
                <ClockIcon className="size-3.5" />
                <span>Hora:</span>
              </div>
              <Input
                type="time"
                value={timeString}
                onChange={(e) => handleTimeChange(e.target.value)}
                className="h-8 w-28 text-xs font-mono"
              />
            </div>
          )}
        </PopoverContent>
      </Popover>
      {showError ? (
        <p id={errorId} className="mt-1 text-xs text-destructive">
          {localError}
        </p>
      ) : null}
    </div>
  );
}
