#include "DiscountCalculator.h"
#include <algorithm>
#include <cstring>
#include <ctime>

namespace BusinessLogic {

    DiscountCalculator::DiscountCalculator()
        : bulkThreshold_(10.0)
        , bulkDiscountRate_(0.15)
        , seasonalMultiplier_(1.0)
        , loyaltyDiscountRate_(0.10)
        , maxDiscountCap_(0.50) {
    }

    DiscountCalculator::~DiscountCalculator() {}

    DiscountResult DiscountCalculator::CalculateDiscount(
        const Product& product, int quantity,
        bool isLoyaltyCustomer, int currentMonth) {

        if (!ValidateProduct(product)) {
            throw std::invalid_argument("Invalid product data");
        }

        DiscountResult result;
        result.OriginalPrice = product.BasePrice * quantity;

        // Calculate individual discount components
        double bulkDiscount = CalculateBulkDiscount(quantity, product.BasePrice);
        double seasonalDiscount = CalculateSeasonalDiscount(currentMonth, result.OriginalPrice);
        double loyaltyDiscount = CalculateLoyaltyDiscount(isLoyaltyCustomer, result.OriginalPrice);

        // Apply discounts cumulatively with cap
        double totalDiscountRate = bulkDiscount + seasonalDiscount + loyaltyDiscount;
        totalDiscountRate = std::min(totalDiscountRate, maxDiscountCap_);

        result.DiscountAmount = result.OriginalPrice * totalDiscountRate;
        result.DiscountedPrice = result.OriginalPrice - result.DiscountAmount;
        result.DiscountPercentage = totalDiscountRate * 100.0;

        // Build applied rule description
        std::string rules;
        if (bulkDiscount > 0) rules += "Bulk ";
        if (seasonalDiscount > 0) rules += "Seasonal ";
        if (loyaltyDiscount > 0) rules += "Loyalty ";
        if (rules.empty()) rules = "Standard ";

        result.AppliedRule = rules + "Pricing";

        return result;
    }

    double DiscountCalculator::CalculateBulkDiscount(int quantity, double unitPrice) {
        if (quantity >= static_cast<int>(bulkThreshold_)) {
            return bulkDiscountRate_;
        }
        return 0.0;
    }

    double DiscountCalculator::CalculateSeasonalDiscount(int month, double price) {
        // Holiday seasons: Nov(11), Dec(12), Jan(1)
        if (month == 11 || month == 12 || month == 1) {
            return 0.20 * seasonalMultiplier_; // 20% holiday discount
        }
        // Summer sale: June(6), July(7)
        if (month == 6 || month == 7) {
            return 0.10 * seasonalMultiplier_;
        }
        return 0.0;
    }

    double DiscountCalculator::CalculateLoyaltyDiscount(bool isLoyalty, double price) {
        return isLoyalty ? loyaltyDiscountRate_ : 0.0;
    }

    bool DiscountCalculator::ValidateProduct(const Product& product) {
        return product.Id > 0 &&
            !product.Name.empty() &&
            product.BasePrice > 0.0 &&
            product.StockQuantity >= 0;
    }

    void DiscountCalculator::SetBulkThreshold(double threshold) {
        bulkThreshold_ = threshold;
    }

    void DiscountCalculator::SetBulkDiscountRate(double rate) {
        bulkDiscountRate_ = std::clamp(rate, 0.0, 1.0);
    }

    void DiscountCalculator::SetSeasonalMultiplier(int month, double multiplier) {
        seasonalMultiplier_ = multiplier;
    }

    // C Interface Implementation
    extern "C" {

        DISCOUNT_API DiscountCalculator* CreateCalculator() {
            return new DiscountCalculator();
        }

        DISCOUNT_API void DestroyCalculator(DiscountCalculator* calc) {
            delete calc;
        }

        DISCOUNT_API DiscountResult CalculateProductDiscount(
            DiscountCalculator* calc,
            int id, const char* name, const char* desc,
            double basePrice, int stock, int categoryId,
            int quantity, bool isLoyalty, int month,
            double* outOriginal, double* outDiscounted,
            double* outAmount, double* outPercent,
            char* outRule, int ruleBufferSize) {

            Product prod{ id, name ? name : "", desc ? desc : "",
                         basePrice, stock, categoryId };

            auto result = calc->CalculateDiscount(prod, quantity, isLoyalty, month);

            *outOriginal = result.OriginalPrice;
            *outDiscounted = result.DiscountedPrice;
            *outAmount = result.DiscountAmount;
            *outPercent = result.DiscountPercentage;

            if (outRule && ruleBufferSize > 0) {
                strncpy_s(outRule, ruleBufferSize,
                    result.AppliedRule.c_str(), _TRUNCATE);
            }

            return result;
        }

    } // extern "C"

} // namespace BusinessLogic