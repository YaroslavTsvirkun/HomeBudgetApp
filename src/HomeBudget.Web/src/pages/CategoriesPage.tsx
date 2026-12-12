import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { categoriesApi, type CategoryInput } from "../api/endpoints";
import { useCategories, useInvalidate } from "../api/queries";
import type { Category, CategoryKind, Household } from "../api/types";
import { categoryKinds } from "../components/domain";
import { FormModal, useForm } from "../components/forms";
import { useToasts } from "../components/Toasts";
import { ActionButton, Badge, Card, ConfirmButton, Empty, Field, PageHeader, QueryState } from "../components/ui";
import { kindPluralLabels } from "../lib/format";
import { categoryFormSchema, type CategoryFormValues } from "../lib/validation";
import { sortAsTree, useHousehold } from "../session/household";

export function CategoriesPage() {
  const { household, canManage } = useHousehold();
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const [showArchived, setShowArchived] = useState(false);
  const [editing, setEditing] = useState<{ category?: Category; kind: CategoryKind; parentId?: string } | null>(null);
  const categories = useCategories(household.id, showArchived);

  const archive = useMutation({
    mutationFn: (id: string) => categoriesApi.archive(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("info", "Категорію архівовано", "Підкатегорії також архівовано; історичні операції збережено."); },
    onError: toasts.failed("Не вдалося архівувати"),
  });
  const restore = useMutation({
    mutationFn: (id: string) => categoriesApi.restore(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("success", "Категорію відновлено"); },
    onError: toasts.failed("Не вдалося відновити"),
  });

  return (
    <>
      <PageHeader
        title="Категорії"
        subtitle="Двохрівнева класифікація доходів і витрат"
        actions={<label className="checkbox"><input type="checkbox" checked={showArchived} onChange={(e) => setShowArchived(e.target.checked)} /> Показати архівні</label>}
      />
      <QueryState query={categories} />

      <div className="grid-2">
        {categoryKinds.map((kind) => {
          const tree = sortAsTree((categories.data ?? []).filter((c) => c.kind === kind));
          return (
            <Card
              key={kind}
              title={kindPluralLabels[kind]}
              actions={canManage ? <button className="btn btn-small" onClick={() => setEditing({ kind })}>+ Категорія</button> : null}
            >
              {categories.data && tree.length === 0 ? <Empty>Категорій немає.</Empty> : null}
              <ul className="category-tree">
                {tree.map(({ category, depth }) => (
                  <li key={category.id} className={`${depth ? "child" : ""} ${category.isArchived ? "archived" : ""}`}>
                    <span className="swatch" style={{ background: category.color ?? "var(--line)" }} />
                    <span className="category-name">
                      {category.icon ? <span aria-hidden="true">{category.icon} </span> : null}
                      {category.name}
                      {category.isArchived ? <> <Badge>архів</Badge></> : null}
                    </span>
                    {canManage ? (
                      <span className="actions">
                        {category.isArchived ? (
                          <ActionButton onClick={() => restore.mutate(category.id)} disabled={restore.isPending && restore.variables === category.id}>Відновити</ActionButton>
                        ) : (
                          <>
                            {depth === 0 ? <ActionButton onClick={() => setEditing({ kind, parentId: category.id })}>+ Під</ActionButton> : null}
                            <ActionButton onClick={() => setEditing({ kind, category })}>Змінити</ActionButton>
                            <ConfirmButton confirmText="В архів?" onConfirm={() => archive.mutate(category.id)} disabled={archive.isPending && archive.variables === category.id}>Архівувати</ConfirmButton>
                          </>
                        )}
                      </span>
                    ) : null}
                  </li>
                ))}
              </ul>
            </Card>
          );
        })}
      </div>

      {editing ? <CategoryForm household={household} {...editing} parents={categories.data ?? []} onClose={() => setEditing(null)} /> : null}
    </>
  );
}

function CategoryForm({ household, category, kind, parentId, parents, onClose }: {
  household: Household;
  category?: Category;
  kind: CategoryKind;
  parentId?: string;
  parents: Category[];
  onClose: () => void;
}) {
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const topLevel = parents.filter((p) => p.kind === kind && !p.parentId && !p.isArchived);

  const save = useMutation({
    mutationFn: async (input: CategoryInput) => {
      if (category) {
        await categoriesApi.update(household.id, category.id, { name: input.name, color: input.color, icon: input.icon });
      } else {
        await categoriesApi.create(household.id, input);
      }
    },
    onSuccess: async () => {
      await invalidate.household(household.id);
      toasts.show("success", category ? "Категорію змінено" : "Категорію створено");
      onClose();
    },
  });

  const form = useForm(
    categoryFormSchema(kind),
    (): CategoryFormValues => ({
      name: category?.name ?? "",
      parent: parentId ?? "",
      color: category?.color ?? "#2f6f5e",
      icon: category?.icon ?? "",
    }),
    (input) => save.mutate(input),
  );
  const { values, set, errors } = form;

  return (
    <FormModal
      title={category ? `Категорія «${category.name}»` : `Нова категорія: ${kindPluralLabels[kind].toLowerCase()}`}
      onClose={onClose}
      onSubmit={form.submit}
      error={save.error}
      pending={save.isPending}
    >
      <Field label="Назва" error={errors.name}>
        {(id, aria) => <input id={id} value={values.name} onChange={(e) => set("name", e.target.value)} required maxLength={64} {...aria} />}
      </Field>
      {category ? null : (
        <Field label="Батьківська категорія">
          {(id) => (
            <select id={id} value={values.parent} onChange={(e) => set("parent", e.target.value)}>
              <option value="">— немає (верхній рівень) —</option>
              {topLevel.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          )}
        </Field>
      )}
      <div className="row">
        <Field label="Колір">{(id) => <input id={id} type="color" value={values.color} onChange={(e) => set("color", e.target.value)} />}</Field>
        <Field label="Значок (емодзі)" error={errors.icon}>
          {(id, aria) => <input id={id} value={values.icon} onChange={(e) => set("icon", e.target.value)} maxLength={32} className="narrow" {...aria} />}
        </Field>
      </div>
    </FormModal>
  );
}
