import { describe, expect, it } from "vitest";
import { CategoryKind } from "../api/types";
import { salary, transaction } from "../test/server";
import { csvCell, toCsv, transactionsCsv } from "./csv";

describe("csv", () => {
  it("quotes cells with separators, quotes and line breaks", () => {
    expect(csvCell("Сільпо")).toBe("Сільпо");
    expect(csvCell("АТБ; Варус")).toBe('"АТБ; Варус"');
    expect(csvCell('ТОВ "Ромашка"')).toBe('"ТОВ ""Ромашка"""');
    expect(csvCell("рядок\nдругий")).toBe('"рядок\nдругий"');
  });

  it("does not let a spreadsheet run user text as a formula", () => {
    expect(csvCell("=1+2")).toBe("'=1+2");
    expect(csvCell("+380501234567")).toBe("'+380501234567");
    expect(csvCell("-5")).toBe("'-5");
    expect(csvCell("@sum")).toBe("'@sum");
  });

  it("starts with a byte order mark and uses CRLF line endings", () => {
    expect(toCsv([["a", "b"], ["c", "d"]])).toBe("﻿a;b\r\nc;d\r\n");
  });

  it("writes transactions with a decimal comma and readable labels", () => {
    const csv = transactionsCsv([
      transaction({ amount: 1250.5, counterparty: "Сільпо", note: "на тиждень" }),
      transaction({ kind: CategoryKind.Income, categoryName: salary.name, amount: 42000, paymentMethod: null, recurringTransactionId: "r1" }),
    ]);

    const lines = csv.slice(1).trimEnd().split("\r\n");
    expect(lines[0]).toBe("Дата;Тип;Категорія;Сума;Валюта;Контрагент;Нотатка;Спосіб оплати;Вніс;Регулярний платіж;Видалено");
    expect(lines[1]).toBe("2026-12-01;Витрата;Продукти;1250,50;UAH;Сільпо;на тиждень;Картка;Олена;;");
    expect(lines[2]).toBe("2026-12-01;Дохід;Зарплата;42000,00;UAH;;;;Олена;так;");
  });
});
