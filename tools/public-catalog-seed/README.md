# Kuwait public catalog seed

Run `dotnet run --project tools/public-catalog-seed/PublicCatalogSeed.csproj` from the repository root. The tool writes only to the local SQL Server `CBKDev` database. It adds missing records and leaves existing records unchanged.

The product SKU and English/Arabic names come from [HSquare Kuwait's public catalog](https://hsquarekuwait.com/collections/all), using its English and Arabic product endpoints. Categories and brands come from the site's bilingual collection directory and [brand index](https://hsquarekuwait.com/pages/brands). Supplier directory examples are genuine Kuwait food companies listed on their official sites: [KDD](https://www.kddc.com/ar/%D8%AA%D9%88%D8%A7%D8%B5%D9%84-%D9%85%D8%B9%D9%86%D8%A7/) and [Jassim Al Wazzan](https://www.wazzan.com/ar/contactus.asp). Product records use `PCS` as their catalog unit; this is an import convention, not a claim about carton conversion.

These public records are for development UI checks. They do not establish a commercial relationship with CBK. The tool does not create locations, stock balances, purchase orders, receipts or transfers because a public catalog cannot establish CBK's actual warehouses or transactions. Catalog availability can change over time.
