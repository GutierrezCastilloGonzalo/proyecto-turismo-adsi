"use client";

import { EditorContent, useEditor } from "@tiptap/react";
import StarterKit from "@tiptap/starter-kit";
import { BoldIcon, ItalicIcon, ListIcon, ListOrderedIcon } from "lucide-react";
import { useEffect } from "react";
import { Button } from "@/components/ui/button";
import { toRichHtml } from "./plain-text-to-html";

function toEditorHtml(value: string): string {
  return toRichHtml(value) || "<p></p>";
}

type Props = {
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
  maxVisibleCharacters?: number;
};

export function RichTextEditor({
  value,
  onChange,
  disabled,
  maxVisibleCharacters = 2000,
}: Props) {
  const editor = useEditor({
    extensions: [
      StarterKit.configure({
        heading: false,
        blockquote: false,
        code: false,
        codeBlock: false,
        horizontalRule: false,
      }),
    ],
    content: toEditorHtml(value),
    editable: !disabled,
    immediatelyRender: false,
    // Un editor vacío devuelve "<p></p>": se emite "" para que el formulario y el
    // API lo traten como "sin relato" (borrar) y no como un HTML que falla al sanear.
    onUpdate: ({ editor: instance }) =>
      onChange(instance.isEmpty ? "" : instance.getHTML()),
  });

  useEffect(() => {
    if (!editor) return;
    const current = editor.isEmpty ? "" : editor.getHTML();
    // Se compara contra lo que emitimos, así un value externo "" (reset, cambio de
    // idioma) también limpia el editor en vez de dejar el texto anterior.
    if (value !== current)
      editor.commands.setContent(toEditorHtml(value), { emitUpdate: false });
    editor.setEditable(!disabled);
  }, [disabled, editor, value]);
  if (!editor) return null;
  const count = editor.getText().trim().length;
  const toggle = (action: () => boolean) => {
    action();
    editor.commands.focus();
  };

  return (
    <div className="overflow-hidden rounded-md border border-input bg-background">
      <div className="flex flex-wrap gap-1 border-b border-border p-1">
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          aria-label="Negrita"
          disabled={disabled}
          onClick={() => toggle(() => editor.chain().toggleBold().run())}
        >
          <BoldIcon />
        </Button>
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          aria-label="Cursiva"
          disabled={disabled}
          onClick={() => toggle(() => editor.chain().toggleItalic().run())}
        >
          <ItalicIcon />
        </Button>
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          aria-label="Lista con viñetas"
          disabled={disabled}
          onClick={() => toggle(() => editor.chain().toggleBulletList().run())}
        >
          <ListIcon />
        </Button>
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          aria-label="Lista numerada"
          disabled={disabled}
          onClick={() => toggle(() => editor.chain().toggleOrderedList().run())}
        >
          <ListOrderedIcon />
        </Button>
      </div>
      <EditorContent
        editor={editor}
        className="rich-content-editor min-h-32 px-3 py-2 text-sm outline-none"
      />
      <div className="border-t border-border px-3 py-1 text-right text-xs text-muted-foreground">
        {count}/{maxVisibleCharacters}
      </div>
    </div>
  );
}
