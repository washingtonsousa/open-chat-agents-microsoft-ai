import { z } from "zod";

const optionalText = z.string().nullish();

export const cardListSchema = z.object({
  type: z.literal("card_list"),
  title: optionalText,
  items: z
    .array(
      z.object({
        title: z.string().min(1),
        description: optionalText,
        image_url: optionalText,
        link: z.object({ label: optionalText, url: z.string() }).nullish(),
      })
    )
    .min(1)
    .max(12),
  truncated: z.boolean().nullish(),
});

export const tableSchema = z.object({
  type: z.literal("table"),
  title: optionalText,
  columns: z.array(z.string()).min(1).max(10),
  rows: z.array(z.array(z.string())).min(1).max(50),
  truncated: z.boolean().nullish(),
});

const num = z.number().finite();
const imageKey = z.string().nullish();

export const vehicleListSchema = z.object({
  type: z.literal("vehicle_list"),
  title: optionalText,
  items: z
    .array(
      z.object({
        id: z.string().nullish(),
        brand: z.string().min(1),
        model: z.string().min(1),
        trim: optionalText,
        year: num.nullish(),
        mileage: num.nullish(),
        fuel: optionalText,
        transmission: optionalText,
        body: optionalText,
        color: optionalText,
        price: num.nonnegative(),
        options: z.array(z.string()).max(12).nullish(),
        options_count: num.nullish(),
        image: imageKey,
      })
    )
    .min(1)
    .max(12),
});

export const productListSchema = z.object({
  type: z.literal("product_list"),
  title: optionalText,
  items: z
    .array(
      z.object({
        id: z.string().nullish(),
        name: z.string().min(1),
        brand: optionalText,
        category: optionalText,
        description: optionalText,
        price: num.nonnegative(),
        old_price: num.nonnegative().nullish(),
        stock: num.nullish(),
        in_stock: z.boolean().nullish(),
        rating: num.nullish(),
        review_count: num.nullish(),
        attributes: z.array(z.object({ label: z.string(), value: z.string() })).max(12).nullish(),
        attributes_count: num.nullish(),
        image: imageKey,
      })
    )
    .min(1)
    .max(12),
});

export const financingSchema = z.object({
  type: z.literal("financing_simulation"),
  vehicle: z
    .object({ id: z.string().nullish(), brand: z.string(), model: z.string(), trim: optionalText, year: num.nullish(), image: imageKey })
    .nullish(),
  price: num.nonnegative(),
  down_payment: num.nonnegative(),
  financed: num.nonnegative(),
  months: num.positive(),
  monthly_rate_percent: num.nullish(),
  installment: num.nonnegative(),
  total_paid: num.nonnegative(),
  note: optionalText,
});

export type VehicleListData = z.infer<typeof vehicleListSchema>;
export type ProductListData = z.infer<typeof productListSchema>;
export type FinancingData = z.infer<typeof financingSchema>;
export type CardListData = z.infer<typeof cardListSchema>;
export type TableData = z.infer<typeof tableSchema>;
