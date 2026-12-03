'use client';

import { Pencil, Trash2 } from 'lucide-react';
import { Button } from '@workora/shared/components/ui/button';

/** Edit / delete buttons for a table row; stops the click from reaching the row. */
export function RowActions({ label, onEdit, onDelete }: { label: string; onEdit?: () => void; onDelete?: () => void }) {
  return (
    <div className="flex justify-end gap-1" onClick={(e) => e.stopPropagation()}>
      {onEdit && <Button size="icon" variant="ghost" aria-label={`Edit ${label}`} onClick={onEdit}><Pencil className="h-4 w-4" /></Button>}
      {onDelete && <Button size="icon" variant="ghost" aria-label={`Delete ${label}`} onClick={onDelete}><Trash2 className="h-4 w-4 text-red-600" /></Button>}
    </div>
  );
}
