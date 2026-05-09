import { useEffect, useRef, useState } from 'react';

interface Props {
  value: number;
  onChange: (value: number) => void;
  min?: number;
  max?: number;
  placeholder?: string;
  className?: string;
}

export function NumberInput({ value, onChange, min = 0, max, placeholder, className }: Props) {
  const [text, setText] = useState(value ? String(value) : '');
  const inputRef = useRef<HTMLInputElement>(null);

  // Sync from parent when not focused (e.g. localStorage restore)
  useEffect(() => {
    if (document.activeElement !== inputRef.current) {
      setText(value ? String(value) : '');
    }
  }, [value]);

  const handleChange = (raw: string) => {
    // Only allow digits
    const digits = raw.replace(/\D/g, '');
    setText(digits);

    if (digits === '') {
      onChange(0);
      return;
    }

    let num = parseInt(digits, 10);
    if (max !== undefined && num > max) num = max;
    onChange(num);
  };

  const handleBlur = () => {
    // Clean up display: show clamped value or empty for 0
    let num = text === '' ? 0 : parseInt(text.replace(/\D/g, '') || '0', 10);
    if (min !== undefined && num < min) num = min;
    if (max !== undefined && num > max) num = max;
    setText(num ? String(num) : '');
    onChange(num);
  };

  return (
    <input
      ref={inputRef}
      type="text"
      inputMode="numeric"
      placeholder={placeholder}
      className={className}
      value={text}
      onChange={e => handleChange(e.target.value)}
      onBlur={handleBlur}
    />
  );
}
